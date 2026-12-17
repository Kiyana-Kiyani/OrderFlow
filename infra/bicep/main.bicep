targetScope = 'subscription'

param location string = 'swedencentral'

@description('Object ID of the person who runs Terraform locally.')
param terraformUserPrincipalId string

@description('Object ID of the orderflow-github service principal that GitHub Actions logs in as.')
param githubPrincipalId string

@description('Name (GUID) of the existing Contributor assignment, so Bicep adopts it instead of adding a second one.')
param githubContributorAssignmentName string

resource stateGroup 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: 'rg-orderflow-tfstate'
  location: location
}

module stateStorage 'state-storage.bicep' = {
  name: 'terraform-state-storage'
  scope: stateGroup
  params: {
    location: location
    writers: [
      {
        principalId: terraformUserPrincipalId
        principalType: 'User'
      }
      {
        principalId: githubPrincipalId
        principalType: 'ServicePrincipal'
      }
    ]
  }
}

module githubAccess 'github-access.bicep' = {
  name: 'github-access'
  scope: resourceGroup('rg-orderflow')
  params: {
    principalId: githubPrincipalId
    contributorAssignmentName: githubContributorAssignmentName
  }
}
