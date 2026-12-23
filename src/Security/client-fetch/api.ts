// React, Vue or plain JS: the same idea with fetch.
// Same origin: the cookie is sent by itself. Another origin: add credentials: 'include'.
function goTo(path: string) {
  window.location.assign(path);
}

export async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url);
  if (res.status === 401) goTo('/login');
  if (res.status === 403) goTo('/denied');
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}`);
  return res.json() as Promise<T>;
}

// usage: const products = await getJson<Product[]>('/api/products');
