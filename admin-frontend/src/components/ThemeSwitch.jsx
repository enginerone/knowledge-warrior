import React from 'react';
import { useTheme } from '../context/ThemeContext';

const THEME_OPTIONS = [
  { id: 'dark', label: 'Dark' },
  { id: 'light', label: 'Light' },
];

export default function ThemeSwitch() {
  const { theme, setTheme } = useTheme();

  return (
    <div
      role="group"
      aria-label="Color theme"
      style={{
        display: 'inline-flex',
        alignItems: 'center',
        gap: '2px',
        padding: '3px',
        backgroundColor: 'var(--bg-card)',
        border: '1px solid var(--border-color)',
        borderRadius: 'var(--radius-md)',
      }}
    >
      {THEME_OPTIONS.map((option) => {
        const isActive = theme === option.id;
        return (
          <button
            key={option.id}
            type="button"
            aria-pressed={isActive}
            onClick={() => setTheme(option.id)}
            style={{
              padding: '5px 11px',
              borderRadius: 'var(--radius-sm)',
              border: 'none',
              backgroundColor: isActive ? 'var(--accent-primary)' : 'transparent',
              color: isActive ? '#ffffff' : 'var(--text-secondary)',
              fontSize: '12px',
              fontWeight: isActive ? 700 : 600,
              cursor: 'pointer',
              transition: 'all var(--transition-fast)',
            }}
          >
            {option.label}
          </button>
        );
      })}
    </div>
  );
}
