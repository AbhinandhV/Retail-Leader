import { useState, useEffect } from 'react';
import { getMachines } from '../api';

export default function MachinesPanel({ officeId, leaderMachineId }) {
  const [machines, setMachines] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!officeId) return;
    loadMachines();
    const interval = setInterval(loadMachines, 5000);
    return () => clearInterval(interval);
  }, [officeId]);

  async function loadMachines() {
    try {
      const data = await getMachines(officeId);
      setMachines(Array.isArray(data) ? data : []);
    } catch (err) {
      console.error('Failed to load machines', err);
    } finally {
      setLoading(false);
    }
  }

  if (loading) return (
    <div className="panel">
      <div className="panel-header"><h2>Machines</h2></div>
      <div className="loading"><span className="spinner"></span> Loading...</div>
    </div>
  );

  return (
    <div className="panel">
      <div className="panel-header">
        <h2>Machines</h2>
        <span className="count">{machines.length}</span>
      </div>
      {machines.length === 0 ? (
        <p className="muted">No machines registered for this office.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Role</th>
              <th>Type</th>
              <th>Eligible</th>
              <th>Status</th>
              <th>Last Heartbeat</th>
            </tr>
          </thead>
          <tbody>
            {machines.map((m) => {
              const isLeader = m.machineId === leaderMachineId;
              return (
                <tr key={m.machineId} className={isLeader ? 'leader-row' : ''}>
                  <td>
                    <span className={`machine-name ${isLeader ? 'is-leader' : ''}`}>{m.machineName}</span>
                  </td>
                  <td>
                    <span className={`badge ${isLeader ? 'badge-leader' : 'badge-follower'}`}>
                      {isLeader ? 'Leader' : 'Follower'}
                    </span>
                  </td>
                  <td>{m.machineType}</td>
                  <td>
                    <span className={m.isEligible ? 'badge-eligible' : 'badge-ineligible'}>
                      {m.isEligible ? '✓ Yes' : '✗ No'}
                    </span>
                  </td>
                  <td>
                    <span className={m.isOnline ? 'badge-active' : 'badge-inactive'}>
                      {m.isOnline ? '● Online' : '○ Offline'}
                    </span>
                  </td>
                  <td>
                    <span className="heartbeat-time">
                      {new Date(m.lastHeartbeatUtc).toLocaleTimeString()}
                    </span>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      )}
    </div>
  );
}
