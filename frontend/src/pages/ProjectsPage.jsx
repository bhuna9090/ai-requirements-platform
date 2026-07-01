import { useEffect, useState, useCallback } from 'react';
import client from '../api/client';
import { useAuth } from '../auth/AuthContext';

const MANAGER_ROLES = ['Administrator', 'Project Manager', 'Business Analyst'];
const STATUSES = [
  { value: 'Active', label: 'Active' },
  { value: 'OnHold', label: 'On Hold' },
  { value: 'Completed', label: 'Completed' }
];

const emptyForm = {
  name: '',
  description: '',
  customer: '',
  domain: '',
  technologyStack: '',
  status: 'Active'
};

function statusLabel(value) {
  return STATUSES.find((s) => s.value === value)?.label || value;
}

export default function ProjectsPage() {
  const { hasRole } = useAuth();
  const canManage = MANAGER_ROLES.some((r) => hasRole(r));
  const canDelete = hasRole('Administrator');

  const [projects, setProjects] = useState([]);
  const [includeArchived, setIncludeArchived] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [showForm, setShowForm] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [form, setForm] = useState(emptyForm);
  const [formError, setFormError] = useState('');
  const [saving, setSaving] = useState(false);

  const [viewProject, setViewProject] = useState(null);

  const loadProjects = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const { data } = await client.get('/projects', { params: { includeArchived } });
      setProjects(data);
    } catch {
      setError('Failed to load projects.');
    } finally {
      setLoading(false);
    }
  }, [includeArchived]);

  useEffect(() => {
    loadProjects();
  }, [loadProjects]);

  const openCreate = () => {
    setEditingId(null);
    setForm(emptyForm);
    setFormError('');
    setShowForm(true);
  };

  const openEdit = (p) => {
    setEditingId(p.id);
    setForm({
      name: p.name,
      description: p.description,
      customer: p.customer,
      domain: p.domain,
      technologyStack: p.technologyStack,
      status: p.status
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
        await client.put(`/projects/${editingId}`, form);
      } else {
        await client.post('/projects', form);
      }
      closeForm();
      await loadProjects();
    } catch (err) {
      const data = err.response?.data;
      let messages = [];
      if (Array.isArray(data?.errors)) messages = data.errors;
      else if (data?.errors && typeof data.errors === 'object') messages = Object.values(data.errors).flat();
      else if (data?.message) messages = [data.message];
      setFormError(messages.length ? messages.join(' ') : 'Failed to save project.');
    } finally {
      setSaving(false);
    }
  };

  const toggleArchive = async (p) => {
    try {
      await client.post(`/projects/${p.id}/${p.isArchived ? 'unarchive' : 'archive'}`);
      await loadProjects();
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to update archive state.');
    }
  };

  const deleteProject = async (p) => {
    if (!window.confirm(`Delete project "${p.name}"? This cannot be undone.`)) return;
    try {
      await client.delete(`/projects/${p.id}`);
      await loadProjects();
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to delete project.');
    }
  };

  return (
    <div className="page">
      <div className="page-header row">
        <div>
          <h2>Projects</h2>
          <p className="muted">Create and manage projects across the platform.</p>
        </div>
        {canManage && <button className="btn btn-primary" onClick={openCreate}>+ New Project</button>}
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="toolbar">
        <label className="field checkbox inline">
          <input type="checkbox" checked={includeArchived} onChange={(e) => setIncludeArchived(e.target.checked)} />
          <span>Include archived</span>
        </label>
      </div>

      <div className="panel">
        {loading ? (
          <div className="muted">Loading projects…</div>
        ) : projects.length === 0 ? (
          <div className="muted">No projects yet.</div>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Name</th>
                <th>Customer</th>
                <th>Domain</th>
                <th>Technology Stack</th>
                <th>Status</th>
                <th>Created By</th>
                <th className="actions-col">Actions</th>
              </tr>
            </thead>
            <tbody>
              {projects.map((p) => (
                <tr key={p.id}>
                  <td>
                    <button className="link-btn" onClick={() => setViewProject(p)}>{p.name}</button>
                    {p.isArchived && <span className="badge badge-inactive tag">Archived</span>}
                  </td>
                  <td>{p.customer}</td>
                  <td>{p.domain}</td>
                  <td>{p.technologyStack}</td>
                  <td><span className={`badge status-${p.status.toLowerCase()}`}>{statusLabel(p.status)}</span></td>
                  <td>{p.createdByName}</td>
                  <td className="actions-col">
                    <button className="btn btn-sm btn-outline" onClick={() => setViewProject(p)}>View</button>
                    {canManage && <button className="btn btn-sm btn-outline" onClick={() => openEdit(p)}>Edit</button>}
                    {canManage && (
                      <button className="btn btn-sm btn-outline" onClick={() => toggleArchive(p)}>
                        {p.isArchived ? 'Unarchive' : 'Archive'}
                      </button>
                    )}
                    {canDelete && <button className="btn btn-sm btn-danger" onClick={() => deleteProject(p)}>Delete</button>}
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
            <h3>{editingId ? 'Edit Project' : 'New Project'}</h3>
            <form onSubmit={submitForm} className="form">
              <label className="field">
                <span>Project Name</span>
                <input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} required maxLength={200} />
              </label>
              <label className="field">
                <span>Description</span>
                <textarea value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} rows={3} />
              </label>
              <label className="field">
                <span>Customer</span>
                <input value={form.customer} onChange={(e) => setForm({ ...form, customer: e.target.value })} maxLength={200} />
              </label>
              <label className="field">
                <span>Domain</span>
                <input value={form.domain} onChange={(e) => setForm({ ...form, domain: e.target.value })} maxLength={200} />
              </label>
              <label className="field">
                <span>Technology Stack</span>
                <input value={form.technologyStack} onChange={(e) => setForm({ ...form, technologyStack: e.target.value })} maxLength={500} />
              </label>
              <label className="field">
                <span>Status</span>
                <select value={form.status} onChange={(e) => setForm({ ...form, status: e.target.value })}>
                  {STATUSES.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
                </select>
              </label>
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

      {viewProject && (
        <div className="modal-overlay" onClick={() => setViewProject(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{viewProject.name}</h3>
            <div className="detail-list">
              <div className="detail-row"><span>Status</span><strong>{statusLabel(viewProject.status)}{viewProject.isArchived ? ' (Archived)' : ''}</strong></div>
              <div className="detail-row"><span>Customer</span><strong>{viewProject.customer || '—'}</strong></div>
              <div className="detail-row"><span>Domain</span><strong>{viewProject.domain || '—'}</strong></div>
              <div className="detail-row"><span>Technology Stack</span><strong>{viewProject.technologyStack || '—'}</strong></div>
              <div className="detail-row"><span>Created By</span><strong>{viewProject.createdByName}</strong></div>
              <div className="detail-row"><span>Created Date</span><strong>{new Date(viewProject.createdAt).toLocaleString()}</strong></div>
              {viewProject.updatedAt && (
                <div className="detail-row"><span>Last Updated</span><strong>{new Date(viewProject.updatedAt).toLocaleString()}</strong></div>
              )}
              <div className="detail-block">
                <span>Description</span>
                <p>{viewProject.description || '—'}</p>
              </div>
            </div>
            <div className="modal-actions">
              <button className="btn btn-outline" onClick={() => setViewProject(null)}>Close</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
