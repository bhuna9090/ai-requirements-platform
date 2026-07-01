import { createContext, useContext, useState } from 'react';
import client from '../api/client';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    const raw = localStorage.getItem('user');
    return raw ? JSON.parse(raw) : null;
  });

  const login = async (userName, password) => {
    const { data } = await client.post('/auth/login', { userName, password });
    localStorage.setItem('token', data.token);
    const loggedInUser = {
      id: data.userId,
      userName: data.userName,
      fullName: data.fullName,
      email: data.email,
      roles: data.roles
    };
    localStorage.setItem('user', JSON.stringify(loggedInUser));
    setUser(loggedInUser);
    return loggedInUser;
  };

  const logout = async () => {
    try {
      await client.post('/auth/logout');
    } catch {
      // token may already be invalid; ignore
    }
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    setUser(null);
  };

  const hasRole = (role) => user?.roles?.includes(role) ?? false;

  return (
    <AuthContext.Provider value={{ user, setUser, login, logout, hasRole }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}
