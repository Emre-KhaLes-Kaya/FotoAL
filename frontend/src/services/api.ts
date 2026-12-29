const API_BASE = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5050/api';

export function getAuthToken(): string | null {
  return localStorage.getItem('fotoal_token');
}

export async function apiFetch<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getAuthToken();
  const headers: Record<string, string> = {
    ...(options.headers as Record<string, string> || {}),
  };

  if (!(options.body instanceof FormData) && !headers['Content-Type']) {
    headers['Content-Type'] = 'application/json';
  }

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (!res.ok) {
    let errMsg = 'Bir hata oluştu.';
    try {
      const data = await res.json();
      errMsg = data.message || errMsg;
    } catch {
      errMsg = res.statusText || errMsg;
    }
    throw new Error(errMsg);
  }

  if (res.status === 204) return {} as T;
  return res.json();
}

export const API_ORIGIN = API_BASE.replace(/\/api$/, '');
