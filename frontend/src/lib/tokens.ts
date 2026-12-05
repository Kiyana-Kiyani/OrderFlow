const accessTokenKey = 'orderflow.accessToken'
const refreshTokenKey = 'orderflow.refreshToken'

export type Tokens = {
  accessToken: string
  refreshToken: string
}

export function getTokens(): Tokens | null {
  const accessToken = localStorage.getItem(accessTokenKey)
  const refreshToken = localStorage.getItem(refreshTokenKey)
  return accessToken && refreshToken ? { accessToken, refreshToken } : null
}

export function saveTokens(tokens: Tokens) {
  localStorage.setItem(accessTokenKey, tokens.accessToken)
  localStorage.setItem(refreshTokenKey, tokens.refreshToken)
}

export function clearTokens() {
  localStorage.removeItem(accessTokenKey)
  localStorage.removeItem(refreshTokenKey)
}
