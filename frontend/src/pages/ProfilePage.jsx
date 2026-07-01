import { useEffect, useState } from 'react';
import client from '../api/client';
import { useAuth } from '../auth/AuthContext';

export default function ProfilePage() {
  const { user, setUser } = useAuth();
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [profile, setProfile] = useState(null);
  const [message, setMessage] = useState(null);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    client.get('/profile').then(({ data }) => {
      setProfile(data);
      setFullName(data.fullName);
      setEmail(data.email);
    });
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setMessage(null);
    setError('');
    setSaving(true);
    try {
      const { data } = await client.put('/profile', { fullName, email });
      setProfile(data);
      const updated = { ...user, fullName: data.fullName, email: data.email };
      localStorage.setItem('user', JSON.stringify(updated));
      setUser(updated);
      setMessage('Profile updated successfully.');
    } catch (err) {
      setError(err.response?.data?.message || 'Failed to update profile.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="page">
      <div className="page-header">
        <h2>My Profile</h2>
        <p className="muted">View and update your account details.</p>
      </div>

      <div className="panel narrow">
        <div className="readonly-row">
          <span>Username</span>
          <strong>{profile?.userName}</strong>
        </div>
        <div className="readonly-row">
          <span>Role</span>
          <strong>{profile?.roles?.join(', ')}</strong>
        </div>

        <form onSubmit={handleSubmit} className="form">
          <label className="field">
            <span>Full Name</span>
            <input value={fullName} onChange={(e) => setFullName(e.target.value)} required />
          </label>
          <label className="field">
            <span>Email</span>
            <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </label>
          {message && <div className="alert alert-success">{message}</div>}
          {error && <div className="alert alert-error">{error}</div>}
          <button className="btn btn-primary" type="submit" disabled={saving}>
            {saving ? 'Saving…' : 'Save Changes'}
          </button>
        </form>
      </div>
    </div>
  );
}
