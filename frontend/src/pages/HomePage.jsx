import { useAuth } from '../auth/AuthContext';

export default function HomePage() {
  const { user } = useAuth();

  return (
    <div className="page">
      <div className="page-header">
        <h2>Welcome, {user?.fullName || user?.userName}</h2>
        <p className="muted">You are signed in to the AI Requirements Engineering Platform.</p>
      </div>

      <div className="card-grid">
        <div className="card">
          <div className="card-label">Your Role</div>
          <div className="card-value">{user?.roles?.join(', ') || '—'}</div>
        </div>
        <div className="card">
          <div className="card-label">Username</div>
          <div className="card-value">{user?.userName}</div>
        </div>
        <div className="card">
          <div className="card-label">Email</div>
          <div className="card-value">{user?.email}</div>
        </div>
      </div>

      <div className="panel">
        <h3>Module 1 — Authentication &amp; User Management</h3>
        <ul className="feature-list">
          <li>JWT-based login &amp; logout</li>
          <li>Role-based authorization (6 roles)</li>
          <li>Profile view &amp; update</li>
          <li>Change password</li>
          <li>Administrator user management</li>
        </ul>
      </div>
    </div>
  );
}
