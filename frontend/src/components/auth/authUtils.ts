const REDIRECT_KEY = 'auth_redirect_to'

/** Store the redirect destination for after sign-in */
export function storeRedirectDestination(destination: string): void {
  if (destination !== '/') {
    sessionStorage.setItem(REDIRECT_KEY, destination)
  }
}

/** Get and clear the stored redirect destination */
export function getAndClearRedirectDestination(): string {
  const destination = sessionStorage.getItem(REDIRECT_KEY) || '/'
  sessionStorage.removeItem(REDIRECT_KEY)
  return destination
}
