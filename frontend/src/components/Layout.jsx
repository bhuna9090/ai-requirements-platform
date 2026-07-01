import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

const ADMIN_ROLE = 'Administrator';

export default function Layout() {
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logout();
    navigate('/login', { replace: true });
  };

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">
          <span className="brand-mark">AI</span>
          <span className="brand-text">Requirements Platform</span>
        </div>
        <nav className="nav">
          <NavLink to="/" end className="nav-link">Dashboard</NavLink>
          <NavLink to="/projects" className="nav-link">Projects</NavLink>
          <NavLink to="/documents" className="nav-link">Documents</NavLink>
          <NavLink to="/profile" className="nav-link">My Profile</NavLink>
          <NavLink to="/change-password" className="nav-link">Change Password</NavLink>
          {hasRole(ADMIN_ROLE) && (
            <NavLink to="/users" className="nav-link">User Management</NavLink>
          )}
        </nav>
        <div className="sidebar-footer">Enterprise Platform &middot; v1</div>
      </aside>

      <div className="main">
        <header className="topbar">
          <div className="topbar-title">Enterprise Requirements Engineering</div>
          <div className="topbar-user">
            <div className="user-meta">
              <span className="user-name">{user?.fullName || user?.userName}</span>
              <span className="user-role">{user?.roles?.join(', ')}</span>
            </div>
            <button className="btn btn-outline" onClick={handleLogout}>Logout</button>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
