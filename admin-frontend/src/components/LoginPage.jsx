import React, { useState } from 'react';
import brandLogo from '../assets/brand-logo.png';
import ThemeSwitch from './ThemeSwitch';

export default function LoginPage({ onLoginSuccess, sessionNotice = '' }) {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!username.trim() || !password.trim()) {
      setError('Please provide both administrator username and password.');
      return;
    }

    setLoading(true);
    setError('');

    try {
      await onLoginSuccess(username.trim(), password);
    } catch (err) {
      setError(err.message || 'Authentication failed. Please verify your admin credentials.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={{
      minHeight: '100vh',
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      justifyContent: 'center',
      backgroundColor: 'var(--bg-primary)',
      backgroundImage: 'radial-gradient(circle at 50% 20%, rgba(59, 130, 246, 0.12) 0%, transparent 60%)',
      padding: '24px',
      position: 'relative',
    }}>
      <div style={{ position: 'absolute', top: '20px', right: '24px' }}>
        <ThemeSwitch />
      </div>

      {/* Brand Card */}
      <div style={{
        width: '100%',
        maxWidth: '440px',
        backgroundColor: 'var(--bg-surface)',
        border: '1px solid var(--border-color)',
        borderRadius: 'var(--radius-lg)',
        padding: '40px 36px',
        boxShadow: 'var(--shadow-lg), 0 0 35px rgba(59, 130, 246, 0.1)',
        backdropFilter: 'blur(16px)',
        animation: 'fadeIn 0.3s ease-out',
      }}>
        {/* Header Icon & Title */}
        <div style={{ textAlign: 'center', marginBottom: '28px' }}>
          <img
            src={brandLogo}
            alt="Knowledge Warrior Logo"
            style={{
              width: '78px',
              height: '78px',
              borderRadius: '18px',
              objectFit: 'cover',
              border: '1px solid rgba(255, 210, 77, 0.6)',
              boxShadow: '0 0 26px rgba(77, 225, 255, 0.35)',
              marginBottom: '14px',
              display: 'inline-block',
            }}
          />

          <h1 style={{
            fontSize: '24px',
            fontWeight: 800,
            color: 'var(--text-primary)',
            letterSpacing: '-0.02em',
          }}>
            KNOWLEDGE WARRIOR
          </h1>
          <p style={{
            fontSize: '13px',
            color: 'var(--text-secondary)',
            marginTop: '6px',
            fontWeight: 500,
          }}>
            Admin Portal Login
          </p>
        </div>

        {/* Security Notice */}
        <div style={{
          backgroundColor: 'rgba(59, 130, 246, 0.06)',
          border: '1px solid rgba(59, 130, 246, 0.2)',
          borderRadius: 'var(--radius-md)',
          padding: '10px 14px',
          fontSize: '12px',
          color: 'var(--text-secondary)',
          marginBottom: '22px',
          display: 'flex',
          alignItems: 'center',
          gap: '8px',
        }}>
          <span>🔒</span>
          <span>Developer-only console. Player registration & login take place inside the Unity game client.</span>
        </div>

        {/* Session Notice */}
        {sessionNotice && !error && (
          <div style={{
            padding: '12px 14px',
            backgroundColor: 'var(--accent-warning-soft)',
            border: '1px solid var(--accent-warning)',
            borderRadius: 'var(--radius-md)',
            color: 'var(--accent-warning-text)',
            fontSize: '13px',
            fontWeight: 600,
            marginBottom: '20px',
          }}>
            {sessionNotice}
          </div>
        )}

        {/* Error message */}
        {error && (
          <div style={{
            padding: '12px 14px',
            backgroundColor: 'var(--accent-danger-glow)',
            border: '1px solid var(--accent-danger)',
            borderRadius: 'var(--radius-md)',
            color: 'var(--accent-danger-text)',
            fontSize: '13px',
            marginBottom: '20px',
            display: 'flex',
            alignItems: 'center',
            gap: '8px',
          }}>
            <span>⚠️</span>
            <span>{error}</span>
          </div>
        )}

        {/* Admin Login Form */}
        <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '18px' }}>
          <div>
            <label style={{
              display: 'block',
              fontSize: '13px',
              fontWeight: 600,
              color: 'var(--text-secondary)',
              marginBottom: '6px',
            }}>
              Administrator Username
            </label>
            <input
              type="text"
              required
              autoFocus
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              placeholder="Enter administrator username"
              style={{
                width: '100%',
                padding: '11px 14px',
                backgroundColor: 'var(--bg-card)',
                border: '1px solid var(--border-color)',
                borderRadius: 'var(--radius-md)',
                color: 'var(--text-primary)',
                fontSize: '14px',
                outline: 'none',
                transition: 'border-color var(--transition-fast)',
              }}
              onFocus={(e) => { e.currentTarget.style.borderColor = 'var(--accent-primary)'; }}
              onBlur={(e) => { e.currentTarget.style.borderColor = 'var(--border-color)'; }}
            />
          </div>

          <div>
            <label style={{
              display: 'block',
              fontSize: '13px',
              fontWeight: 600,
              color: 'var(--text-secondary)',
              marginBottom: '6px',
            }}>
              Password
            </label>
            <input
              type="password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter administrator password"
              style={{
                width: '100%',
                padding: '11px 14px',
                backgroundColor: 'var(--bg-card)',
                border: '1px solid var(--border-color)',
                borderRadius: 'var(--radius-md)',
                color: 'var(--text-primary)',
                fontSize: '14px',
                outline: 'none',
                transition: 'border-color var(--transition-fast)',
              }}
              onFocus={(e) => { e.currentTarget.style.borderColor = 'var(--accent-primary)'; }}
              onBlur={(e) => { e.currentTarget.style.borderColor = 'var(--border-color)'; }}
            />
          </div>

          {/* Sign In Button */}
          <button
            type="submit"
            disabled={loading}
            style={{
              marginTop: '8px',
              padding: '13px',
              backgroundColor: 'var(--accent-primary)',
              color: '#ffffff',
              border: 'none',
              borderRadius: 'var(--radius-md)',
              fontSize: '15px',
              fontWeight: 700,
              cursor: loading ? 'not-allowed' : 'pointer',
              opacity: loading ? 0.75 : 1,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              gap: '8px',
              boxShadow: '0 4px 14px rgba(59, 130, 246, 0.4)',
              transition: 'all var(--transition-fast)',
            }}
            onMouseEnter={(e) => { if (!loading) e.currentTarget.style.backgroundColor = 'var(--accent-primary-hover)'; }}
            onMouseLeave={(e) => { if (!loading) e.currentTarget.style.backgroundColor = 'var(--accent-primary)'; }}
          >
            {loading ? (
              <span>Authenticating...</span>
            ) : (
              <span>Sign In to Admin Console</span>
            )}
          </button>
        </form>
      </div>
    </div>
  );
}
