const DEFAULT_CLOUD_API_BASE_URL = 'https://knowledge-warrior-production.up.railway.app/api/v1';

function resolveApiBaseUrl() {
  const rawEnvUrl = (import.meta.env.VITE_API_BASE_URL || '').trim();
  const baseCandidate = rawEnvUrl || (import.meta.env.PROD ? DEFAULT_CLOUD_API_BASE_URL : '');

  if (!baseCandidate) {
    return '/api/v1';
  }

  const trimmed = baseCandidate
    .replace(/\/+$/, '')
    .replace(/\/api\/v1\/health$/i, '/api/v1')
    .replace(/\/health$/i, '');

  return trimmed.endsWith('/api/v1') ? trimmed : `${trimmed}/api/v1`;
}

export const API_BASE = resolveApiBaseUrl();
export const SESSION_INVALIDATED_EVENT = 'kw:session-invalidated';
const SESSION_INVALID_CODES = new Set([
  'SESSION_REPLACED',
  'SESSION_INVALID',
  'SESSION_INACTIVE_EXPIRED',
  'ACCOUNT_BANNED',
]);

function getAuthHeaders(isMultipart = false) {
  const token = localStorage.getItem('kw_admin_token');
  const headers = {};
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }
  if (!isMultipart) {
    headers['Content-Type'] = 'application/json';
  }
  return headers;
}

export async function request(endpoint, options = {}) {
  const isMultipart = options.body instanceof FormData;
  const headers = {
    ...getAuthHeaders(isMultipart),
    ...options.headers,
  };

  const response = await fetch(`${API_BASE}${endpoint}`, {
    ...options,
    headers,
  });

  const data = await response.json().catch(() => ({}));

  if (!response.ok) {
    const errorMsg = data.message || data.error || `HTTP error ${response.status}`;
    if (
      (response.status === 401 || response.status === 403) &&
      localStorage.getItem('kw_admin_token') &&
      (SESSION_INVALID_CODES.has(data.code) || response.status === 401)
    ) {
      localStorage.removeItem('kw_admin_token');
      window.dispatchEvent(
        new CustomEvent(SESSION_INVALIDATED_EVENT, {
          detail: { code: data.code || 'SESSION_INVALID', message: errorMsg },
        })
      );
    }
    const err = new Error(errorMsg);
    err.status = response.status;
    err.data = data;
    throw err;
  }

  return data;
}

export const api = {
  // Auth
  register: (username, email, password) =>
    request('/auth/register', {
      method: 'POST',
      body: JSON.stringify({ username, email, password }),
    }),

  login: (username, password) =>
    request('/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),

  logout: () =>
    request('/auth/logout', {
      method: 'POST',
    }),

  getMe: () => request('/auth/me'),

  // Public / Shared
  getHealth: () => request('/health'),
  getBiomes: () => request('/questions/biomes'),
  getQuestions: (params = {}) => {
    const qs = new URLSearchParams(params).toString();
    return request(`/questions${qs ? `?${qs}` : ''}`);
  },
  getLeaderboard: (period = 'all') => request(`/leaderboard/global?period=${encodeURIComponent(period)}`),

  // Admin
  getStats: () => request('/admin/stats'),
  getRegisteredUsers: () => request('/admin/users'),
  setUserBanStatus: (id, banned) =>
    request(`/admin/users/${id}/ban`, {
      method: 'PUT',
      body: JSON.stringify({ banned }),
    }),
  deleteUser: (id) =>
    request(`/admin/users/${id}`, {
      method: 'DELETE',
    }),
  getPendingQuestions: () => request('/admin/pending-questions'),
  uploadPdf: (formData) =>
    request('/admin/upload-pdf', {
      method: 'POST',
      body: formData,
    }),
  approveQuestion: (id, payload = {}) =>
    request(`/admin/approve-question/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
  approveQuestionsBulk: async (ids = [], approveAll = false) => {
    try {
      return await request('/admin/approve-questions-bulk', {
        method: 'PUT',
        body: JSON.stringify({ ids, approveAll }),
      });
    } catch (err) {
      if (err.status === 404 && Array.isArray(ids) && ids.length > 0) {
        let approvedCount = 0;
        for (const id of ids) {
          await request(`/admin/approve-question/${id}`, {
            method: 'PUT',
            body: JSON.stringify({}),
          });
          approvedCount++;
        }
        return { approvedCount, duplicatesSkipped: 0, approvedIds: ids };
      }
      throw err;
    }
  },
  rejectQuestionsBulk: async (ids = []) => {
    try {
      return await request('/admin/reject-questions-bulk', {
        method: 'PUT',
        body: JSON.stringify({ ids }),
      });
    } catch (err) {
      if (err.status === 404 && Array.isArray(ids) && ids.length > 0) {
        for (const id of ids) {
          await request(`/admin/reject-question/${id}`, { method: 'PUT' });
        }
        return { rejectedCount: ids.length, rejectedIds: ids };
      }
      throw err;
    }
  },
  rejectQuestion: (id) =>
    request(`/admin/reject-question/${id}`, {
      method: 'PUT',
    }),
};
