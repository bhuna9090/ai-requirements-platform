import { useEffect, useState, useCallback } from 'react';
import client from '../api/client';
import { useAuth } from '../auth/AuthContext';

const emptyForm = {
  userName: '',
  email: '',
  fullName: '',
  password: '',
  role: '',
  isActive: true
};

export default function UsersPage() {
  const { user: currentUser } = useAuth();
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [form, setForm] = useState(emptyForm);
  const [formError, setFormError] = useState('');
  const [saving, setSaving] = useState(false);

  const loadUsers = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [usersRes, rolesRes] = await Promise.all([
        client.get('/users'),
        client.get('/users/roles')
      ]);
      setUsers(usersRes.data);
      setRoles(rolesRes.data);
    } catch {
      setError('Failed to load users.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

  const openCreate = () => {
    setEditingId(null);
    setForm({ ...emptyForm, role: roles[0] || '' });
    setFormError('');
    setShowForm(true);
  };

  const openEdit = (u) => {
    setEditingId(u.id);
    setForm({
      userName: u.userName,
      email: u.email,
      fullName: u.fullName,
      password: '',
      role: u.roles?.[0] || '',
      isActive: u.isActive
    });
    setFormError('');
    setShowForm(true);
  };

  const closeForm = () => {
    setShowForm(false);
    setEditingId(null);
    setForm(emptyForm);
  };

  const submitForm = async (e) => {
    e.preventDefault();
    setFormError('');
    setSaving(true);
    try {
      if (editingId) {
        await client.put(`/users/${editingId}`, {
          fullName: form.fullName,
          email: form.email,
          role: form.role,
          isActive: form.isActive
        });
      } else {
        await client.post('/users', {
          userName: form.userName,
          email: form.email,
          fullName: form.fullName,
          password: form.password,
          role: form.role
        });
      }
      closeForm();
      await loadUsers();
    } catch (err) {
      const data = err.response?.data;
      const messages = data?.errors ? (Array.isArray(data.errors) ? data.errors : Object.values(data.errors).flat()) : null;
      setFormError(messages ? messages.join(' ') : (data?.message || 'Failed to save user.'));
    } finally {
      setSaving(false);
    }
  };

  const deleteUser = async (u) => {
    if (!window.confirm(`Delete user "${u.userName}"? This cannot be undone.`)) {
      return;
    }
    try {
      await client.delete(`/users/${u.id}`);
      await loadUsers();
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to delete user.');
    }
  };

  return (
    <div className="page">
      <div className="page-header row">
        <div>
          <h2>User Management</h2>
          <p className="muted">Create and manage platform users and their roles.</p>
        </div>
        <button className="btn btn-primary" onClick={openCreate}>+ New User</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="panel">
        {loading ? (
          <div className="muted">Loading users…</div>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Username</th>
                <th>Full Name</th>
                <th>Email</th>
                <th>Role</th>
                <th>Status</th>
                <th className="actions-col">Actions</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id}>
                  <td>{u.userName}</td>
                  <td>{u.fullName}</td>
                  <td>{u.email}</td>
                  <td>{u.roles?.join(', ')}</td>
                  <td>
                    <span className={`badge ${u.isActive ? 'badge-active' : 'badge-inactive'}`}>
                      {u.isActive ? 'Active' : 'Inactive'}
                    </span>
                  </td>
                  <td className="actions-col">
                    <button className="btn btn-sm btn-outline" onClick={() => openEdit(u)}>Edit</button>
                    {u.id !== currentUser?.id && (
                      <button className="btn btn-sm btn-danger" onClick={() => deleteUser(u)}>Delete</button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {showForm && (
        <div className="modal-overlay" onClick={closeForm}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{editingId ? 'Edit User' : 'New User'}</h3>
            <form onSubmit={submitForm} className="form">
              {!editingId && (
                <label className="field">
                  <span>Username</span>
                  <input value={form.userName} onChange={(e) => setForm({ ...form, userName: e.target.value })} required />
                </label>
              )}
              <label className="field">
                <span>Full Name</span>
                <input value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
              </label>
              <label className="field">
                <span>Email</span>
                <input type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} required />
              </label>
              {!editingId && (
                <label className="field">
                  <span>Password</span>
                  <input type="password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} required minLength={8} />
                </label>
              )}
              <label className="field">
                <span>Role</span>
                <select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value })} required>
                  {roles.map((r) => <option key={r} value={r}>{r}</option>)}
                </select>
              </label>
              {editingId && (
                <label className="field checkbox">
                  <input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} />
                  <span>Active</span>
                </label>
              )}
              {formError && <div className="alert alert-error">{formError}</div>}
              <div className="modal-actions">
                <button type="button" className="btn btn-outline" onClick={closeForm}>Cancel</button>
                <button type="submit" className="btn btn-primary" disabled={saving}>
                  {saving ? 'Saving…' : (editingId ? 'Save' : 'Create')}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
