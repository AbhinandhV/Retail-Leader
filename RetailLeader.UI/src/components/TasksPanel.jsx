import { useState, useEffect } from 'react';
import { getTaskHistory } from '../api';

export default function TasksPanel({ officeId }) {
  const [tasks, setTasks] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!officeId) return;
    loadTasks();
    const interval = setInterval(loadTasks, 5000);
    return () => clearInterval(interval);
  }, [officeId]);

  async function loadTasks() {
    try {
      const data = await getTaskHistory(officeId, 10);
      setTasks(Array.isArray(data) ? data : []);
    } catch (err) {
      console.error('Failed to load tasks', err);
    } finally {
      setLoading(false);
    }
  }

  function toLocalTime(utcStr) {
    if (!utcStr) return '—';
    const s = utcStr.endsWith('Z') ? utcStr : utcStr + 'Z';
    return new Date(s).toLocaleTimeString();
  }

  function statusBadgeClass(status) {
    if (status === 'Completed') return 'badge badge-completed';
    if (status === 'Failed') return 'badge badge-failed';
    if (status === 'Started') return 'badge badge-started';
    return 'badge badge-follower';
  }

  if (loading) return (
    <div className="panel">
      <div className="panel-header"><h2>Task Executions</h2></div>
      <div className="loading"><span className="spinner"></span> Loading...</div>
    </div>
  );

  return (
    <div className="panel">
      <div className="panel-header">
        <h2>Task Executions</h2>
        <span className="count">{tasks.length}</span>
      </div>
      {tasks.length === 0 ? (
        <p className="muted">No tasks executed yet.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Task</th>
              <th>Status</th>
              <th>Started</th>
              <th>Completed</th>
              <th>Version</th>
              <th>Result / Error</th>
            </tr>
          </thead>
          <tbody>
            {tasks.map((t) => (
              <tr key={t.taskExecutionId}>
                <td><span className="task-name">{t.taskName}</span></td>
                <td>
                  <span className={statusBadgeClass(t.status)}>{t.status}</span>
                </td>
                <td>
                  <span className="task-time">
                    {toLocalTime(t.startedUtc)}
                  </span>
                </td>
                <td>
                  <span className="task-time">
                    {toLocalTime(t.completedUtc)}
                  </span>
                </td>
                <td><span className="task-version">{t.leadershipVersion}</span></td>
                <td className="result-cell">
                  {t.errorMessage || t.resultPayload || '—'}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}
