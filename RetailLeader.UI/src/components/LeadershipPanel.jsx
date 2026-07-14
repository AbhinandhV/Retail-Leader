import { useState, useEffect } from 'react';
import { getLeadership, getMachines } from '../api';

export default function LeadershipPanel({ officeId, onLeaderChange }) {
  const [leadership, setLeadership] = useState(null);
  const [leaderName, setLeaderName] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!officeId) return;
    loadLeadership();
    const interval = setInterval(loadLeadership, 3000);
    return () => clearInterval(interval);
  }, [officeId]);

  async function loadLeadership() {
    try {
      const data = await getLeadership(officeId);
      setLeadership(data);

      const leaderId = data?.isExpired ? null : data?.leaderMachineId;
      onLeaderChange?.(leaderId);

      if (leaderId) {
        const machines = await getMachines(officeId);
        const leader = machines.find((m) => m.machineId === leaderId);
        setLeaderName(leader?.machineName || null);
      } else {
        setLeaderName(null);
      }
    } catch (err) {
      console.error('Failed to load leadership', err);
    } finally {
      setLoading(false);
    }
  }

  if (loading) return (
    <div className="panel">
      <div className="panel-header"><h2>Leadership</h2></div>
      <div className="loading"><span className="spinner"></span> Loading...</div>
    </div>
  );

  if (!leadership) return (
    <div className="panel">
      <div className="panel-header"><h2>Leadership</h2></div>
      <p className="muted">No leadership data.</p>
    </div>
  );

  const { leaderMachineId, leaseExpiryUtc, version, isExpired, message } = leadership;

  return (
    <div className="panel">
      <div className="panel-header">
        <h2>Leadership</h2>
      </div>
      <div className="leadership-card">
        <div className={`leadership-status ${isExpired ? 'expired' : 'active'}`}>
          <span className={`status-dot ${isExpired ? 'red' : 'green'}`}></span>
          <span>{isExpired ? 'No Active Leader' : 'Leader Active'}</span>
        </div>

        <div className="leader-info-grid">
          <div className="info-item">
            <div className="info-label">Current Leader</div>
            <div className="info-value">
              {leaderName ? (
                <>{leaderName} <span className="machine-id-small">({leaderMachineId?.slice(0, 8)}…)</span></>
              ) : leaderMachineId ? (
                <span className="machine-id-small">{leaderMachineId}</span>
              ) : '—'}
            </div>
          </div>

          <div className="info-item">
            <div className="info-label">Lease Expiry</div>
            <div className="info-value">
              {leaseExpiryUtc ? new Date(leaseExpiryUtc).toLocaleTimeString() : '—'}
            </div>
          </div>

          <div className="info-item">
            <div className="info-label">Fencing Token</div>
            <div className="info-value version">{version}</div>
          </div>

          <div className="info-item">
            <div className="info-label">Status</div>
            <div className={`status-message ${isExpired ? 'expired' : 'active'}`}>
              {message}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
