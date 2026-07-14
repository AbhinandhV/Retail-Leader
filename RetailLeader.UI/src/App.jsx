import { useState } from 'react';
import MachinesPanel from './components/MachinesPanel';
import LeadershipPanel from './components/LeadershipPanel';
import TasksPanel from './components/TasksPanel';
import './App.css';

function App() {
  const [officeId, setOfficeId] = useState('OFFICE-101');
  const [leaderMachineId, setLeaderMachineId] = useState(null);

  return (
    <div className="app">
      <header>
        <h1>Retail Leader Dashboard</h1>
        <div className="office-selector">
          <label htmlFor="officeId">Office ID</label>
          <input
            id="officeId"
            type="text"
            value={officeId}
            onChange={(e) => setOfficeId(e.target.value)}
            placeholder="e.g. OFFICE-101"
          />
        </div>
      </header>

      <main>
        <LeadershipPanel officeId={officeId} onLeaderChange={setLeaderMachineId} />
        <MachinesPanel officeId={officeId} leaderMachineId={leaderMachineId} />
        <TasksPanel officeId={officeId} />
      </main>
    </div>
  );
}

export default App;
