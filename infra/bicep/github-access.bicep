param principalId string
param contributorAssignmentName string

var contributor = 'b24988ac-6180-42a0-ab88-20f7382dd24c'

resource contributorRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: contributorAssignmentName
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', contributor)
  }
}
