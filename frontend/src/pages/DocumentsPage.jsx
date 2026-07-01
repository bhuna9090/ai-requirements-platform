import { useEffect, useState, useCallback, useRef } from 'react';
import client from '../api/client';
import { useAuth } from '../auth/AuthContext';

const MANAGER_ROLES = ['Administrator', 'Project Manager', 'Business Analyst'];

const DOC_TYPES = [
  { value: 'BRD', label: 'BRD' },
  { value: 'FRD', label: 'FRD' },
  { value: 'UserStories', label: 'User Stories' },
  { value: 'MeetingNotes', label: 'Meeting Notes' },
  { value: 'Other', label: 'Other' }
];

function typeLabel(value) {
  return DOC_TYPES.find((t) => t.value === value)?.label || value;
}

function formatSize(bytes) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

export default function DocumentsPage() {
  const { hasRole } = useAuth();
  const canManage = MANAGER_ROLES.some((r) => hasRole(r));

  const [projects, setProjects] = useState([]);
  const [projectId, setProjectId] = useState('');
  const [documents, setDocuments] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const [showUpload, setShowUpload] = useState(false);
  const [uploadName, setUploadName] = useState('');
  const [uploadType, setUploadType] = useState('BRD');
  const [lockName, setLockName] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [uploadError, setUploadError] = useState('');
  const fileInputRef = useRef(null);

  const [preview, setPreview] = useState(null);
  const [history, setHistory] = useState(null);

  useEffect(() => {
    client.get('/projects').then(({ data }) => {
      setProjects(data);
      if (data.length > 0) setProjectId(data[0].id);
    });
  }, []);

  const loadDocuments = useCallback(async () => {
    if (!projectId) {
      setDocuments([]);
      return;
    }
    setLoading(true);
    setError('');
    try {
      const { data } = await client.get('/documents', { params: { projectId } });
      setDocuments(data);
    } catch {
      setError('Failed to load documents.');
    } finally {
      setLoading(false);
    }
  }, [projectId]);

  useEffect(() => {
    loadDocuments();
  }, [loadDocuments]);

  const openUpload = () => {
    setUploadName('');
    setUploadType('BRD');
    setLockName(false);
    setUploadError('');
    setShowUpload(true);
  };

  const openNewVersion = (doc) => {
    setUploadName(doc.name);
    setUploadType(doc.type);
    setLockName(true);
    setUploadError('');
    setShowUpload(true);
  };

  const closeUpload = () => {
    setShowUpload(false);
    if (fileInputRef.current) fileInputRef.current.value = '';
  };

  const submitUpload = async (e) => {
    e.preventDefault();
    setUploadError('');

    const file = fileInputRef.current?.files?.[0];
    if (!file) {
      setUploadError('Please choose a file.');
      return;
    }

    const formData = new FormData();
    formData.append('projectId', projectId);
    formData.append('type', uploadType);
    if (uploadName.trim()) formData.append('name', uploadName.trim());
    formData.append('file', file);

    setUploading(true);
    try {
      await client.post('/documents/upload', formData);
      closeUpload();
      await loadDocuments();
    } catch (err) {
      const data = err.response?.data;
      setUploadError(data?.message || 'Upload failed.');
    } finally {
      setUploading(false);
    }
  };

  const openPreview = async (versionId) => {
    try {
      const { data } = await client.get(`/documents/versions/${versionId}/preview`);
      setPreview(data);
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to load preview.');
    }
  };

  const openHistory = async (doc) => {
    try {
      const { data } = await client.get(`/documents/${doc.id}/versions`);
      setHistory({ name: doc.name, versions: data });
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to load version history.');
    }
  };

  const downloadVersion = async (versionId, fileName) => {
    try {
      const res = await client.get(`/documents/versions/${versionId}/download`, { responseType: 'blob' });
      const url = URL.createObjectURL(res.data);
      const a = document.createElement('a');
      a.href = url;
      a.download = fileName;
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to download file.');
    }
  };

  const deleteDocument = async (doc) => {
    if (!window.confirm(`Delete document "${doc.name}" and all its versions? This cannot be undone.`)) return;
    try {
      await client.delete(`/documents/${doc.id}`);
      await loadDocuments();
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to delete document.');
    }
  };

  return (
    <div className="page">
      <div className="page-header row">
        <div>
          <h2>Documents</h2>
          <p className="muted">Upload and manage requirement documents for a project.</p>
        </div>
        {canManage && projectId && <button className="btn btn-primary" onClick={openUpload}>+ Upload Document</button>}
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="toolbar">
        <label className="field">
          <span>Project</span>
          <select value={projectId} onChange={(e) => setProjectId(e.target.value)}>
            {projects.length === 0 && <option value="">No projects available</option>}
            {projects.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </label>
      </div>

      <div className="panel">
        {loading ? (
          <div className="muted">Loading documents…</div>
        ) : documents.length === 0 ? (
          <div className="muted">No documents uploaded for this project yet.</div>
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>Document Name</th>
                <th>Type</th>
                <th>Version</th>
                <th>Status</th>
                <th>Uploaded By</th>
                <th>Upload Date</th>
                <th className="actions-col">Actions</th>
              </tr>
            </thead>
            <tbody>
              {documents.map((d) => (
                <tr key={d.id}>
                  <td>
                    <button className="link-btn" onClick={() => openPreview(d.latestVersionId)}>{d.name}</button>
                  </td>
                  <td>{typeLabel(d.type)}</td>
                  <td>v{d.latestVersionNumber}{d.versionCount > 1 ? ` (${d.versionCount})` : ''}</td>
                  <td><span className={`badge status-${d.status.toLowerCase()}`}>{d.status}</span></td>
                  <td>{d.uploadedByName}</td>
                  <td>{new Date(d.uploadedAt).toLocaleString()}</td>
                  <td className="actions-col">
                    <button className="btn btn-sm btn-outline" onClick={() => openPreview(d.latestVersionId)}>Preview</button>
                    <button className="btn btn-sm btn-outline" onClick={() => downloadVersion(d.latestVersionId, d.name)}>Download</button>
                    <button className="btn btn-sm btn-outline" onClick={() => openHistory(d)}>History</button>
                    {canManage && <button className="btn btn-sm btn-outline" onClick={() => openNewVersion(d)}>New Version</button>}
                    {canManage && <button className="btn btn-sm btn-danger" onClick={() => deleteDocument(d)}>Delete</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {showUpload && (
        <div className="modal-overlay" onClick={closeUpload}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{lockName ? 'Upload New Version' : 'Upload Document'}</h3>
            <form onSubmit={submitUpload} className="form">
              <label className="field">
                <span>Document Name {lockName ? '' : '(optional — defaults to file name)'}</span>
                <input value={uploadName} onChange={(e) => setUploadName(e.target.value)} disabled={lockName} placeholder="e.g. Business Requirements" />
              </label>
              <label className="field">
                <span>Document Type</span>
                <select value={uploadType} onChange={(e) => setUploadType(e.target.value)} disabled={lockName}>
                  {DOC_TYPES.map((t) => <option key={t.value} value={t.value}>{t.label}</option>)}
                </select>
              </label>
              <label className="field">
                <span>File (PDF, DOCX or TXT)</span>
                <input type="file" ref={fileInputRef} accept=".pdf,.docx,.txt" required />
              </label>
              {uploadError && <div className="alert alert-error">{uploadError}</div>}
              <div className="modal-actions">
                <button type="button" className="btn btn-outline" onClick={closeUpload}>Cancel</button>
                <button type="submit" className="btn btn-primary" disabled={uploading}>
                  {uploading ? 'Uploading…' : 'Upload'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {preview && (
        <div className="modal-overlay" onClick={() => setPreview(null)}>
          <div className="modal modal-wide" onClick={(e) => e.stopPropagation()}>
            <h3>{preview.documentName} — v{preview.versionNumber}</h3>
            <div className="preview-meta">
              <span className={`badge status-${preview.status.toLowerCase()}`}>{preview.status}</span>
              <span className="muted">{preview.pageCount} page(s)</span>
            </div>
            {preview.status === 'Failed' ? (
              <div className="alert alert-error">Text extraction failed for this document.</div>
            ) : (
              <pre className="preview-text">{preview.text || '(No text extracted.)'}</pre>
            )}
            <div className="modal-actions">
              <button className="btn btn-outline" onClick={() => setPreview(null)}>Close</button>
            </div>
          </div>
        </div>
      )}

      {history && (
        <div className="modal-overlay" onClick={() => setHistory(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>Version History — {history.name}</h3>
            <table className="table">
              <thead>
                <tr>
                  <th>Version</th>
                  <th>File</th>
                  <th>Size</th>
                  <th>Uploaded By</th>
                  <th>Date</th>
                  <th className="actions-col"></th>
                </tr>
              </thead>
              <tbody>
                {history.versions.map((v) => (
                  <tr key={v.id}>
                    <td>v{v.versionNumber}</td>
                    <td>{v.fileName}</td>
                    <td>{formatSize(v.sizeBytes)}</td>
                    <td>{v.uploadedByName}</td>
                    <td>{new Date(v.uploadedAt).toLocaleString()}</td>
                    <td className="actions-col">
                      <button className="btn btn-sm btn-outline" onClick={() => openPreview(v.id)}>Preview</button>
                      <button className="btn btn-sm btn-outline" onClick={() => downloadVersion(v.id, v.fileName)}>Download</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            <div className="modal-actions">
              <button className="btn btn-outline" onClick={() => setHistory(null)}>Close</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
