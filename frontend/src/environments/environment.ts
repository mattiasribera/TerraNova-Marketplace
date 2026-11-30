/** Local development and the default production build: API on the same machine. */
export const environment = {
  apiUrl: 'http://localhost:5160',
  /** Public portfolio demo build (`--configuration production,demo`): one-click sign-in buttons. */
  demo: false,
};
