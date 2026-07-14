const API_BASE = 'http://localhost:5174';

async function request(url, options = {}) {
  const response = await fetch(`${API_BASE}${url}`, {
    headers: { 'Content-Type': 'application/json' },
    ...options,
  });
  return response.json();
}

// ───── Machines ─────

export function getMachines(officeId) {
  const query = officeId ? `?officeId=${officeId}` : '';
  return request(`/api/machines${query}`);
}

export function registerMachine(data) {
  return request('/api/machines/register', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export function sendHeartbeat(machineId) {
  return request('/api/machines/heartbeat', {
    method: 'POST',
    body: JSON.stringify({ machineId }),
  });
}

// ───── Leadership ─────

export function getLeadership(officeId) {
  return request(`/api/leadership/${officeId}`);
}

export function acquireLeadership(officeId, machineId) {
  return request('/api/leadership/acquire', {
    method: 'POST',
    body: JSON.stringify({ officeId, machineId }),
  });
}

export function renewLeadership(officeId, machineId, version) {
  return request('/api/leadership/renew', {
    method: 'POST',
    body: JSON.stringify({ officeId, machineId, version }),
  });
}

// ───── Tasks ─────

export function getLatestTask(officeId) {
  return request(`/api/tasks/${officeId}/latest`);
}

export function getTaskHistory(officeId, count = 10) {
  return request(`/api/tasks/${officeId}/history?count=${count}`);
}
