import React from 'react';

export default function DashboardOverview({ stats, onNavigate }) {
  const cards = [
    {
      title: 'Live Approved Pool',
      value: stats?.questions?.approved ?? 0,
      icon: '🛡️',
      color: 'var(--accent-success)',
      sub: 'Active in mobile client runs',
      action: () => onNavigate('bank'),
      actionLabel: 'Browse Bank',
    },
    {
      title: 'Pending Review',
      value: stats?.questions?.pending ?? 0,
      icon: '⏳',
      color: 'var(--accent-warning)',
      sub: 'AI-generated questions waiting for approval',
      action: () => onNavigate('review'),
      actionLabel: 'Open Queue',
    },
    {
      title: 'Registered Warriors',
      value: stats?.playersCount ?? 0,
      icon: '👥',
      color: 'var(--accent-primary)',
      sub: 'Registered player accounts',
      action: () => onNavigate('users'),
      actionLabel: 'Track Registered Users',
    },
    {
      title: 'Lesson PDF Uploads',
      value: stats?.uploadsCount ?? 0,
      icon: '📑',
      color: 'var(--accent-purple)',
      sub: 'Lesson PDFs processed',
      action: () => onNavigate('ingestion'),
      actionLabel: 'Upload Lesson PDF',
    },
  ];

  return (
    <div>
      <div style={{ marginBottom: '28px' }}>
        <h2 style={{ fontSize: '26px', fontWeight: 800, color: 'var(--text-primary)' }}>
          Lesson & Game Dashboard
        </h2>
        <p style={{ fontSize: '14px', color: 'var(--text-secondary)', marginTop: '4px' }}>
          Overview of approved questions, AI question generation, and registered players.
        </p>
      </div>

      {/* Metric Cards Grid */}
      <div style={{
        display: 'grid',
        gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))',
        gap: '20px',
        marginBottom: '32px',
      }}>
        {cards.map((c, idx) => (
          <div
            key={idx}
            style={{
              backgroundColor: 'var(--bg-surface)',
              border: '1px solid var(--border-color)',
              borderRadius: 'var(--radius-lg)',
              padding: '24px',
              boxShadow: 'var(--shadow-sm)',
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'space-between',
            }}
          >
            <div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '12px' }}>
                <span style={{ fontSize: '13px', fontWeight: 600, color: 'var(--text-secondary)' }}>
                  {c.title}
                </span>
                <span style={{ fontSize: '22px' }}>{c.icon}</span>
              </div>
              <div style={{ fontSize: '32px', fontWeight: 800, color: c.color, letterSpacing: '-0.02em' }}>
                {c.value}
              </div>
              <div style={{ fontSize: '12px', color: 'var(--text-muted)', marginTop: '4px' }}>
                {c.sub}
              </div>
            </div>

            <button
              onClick={c.action}
              style={{
                marginTop: '18px',
                padding: '8px 12px',
                backgroundColor: 'var(--bg-card)',
                border: '1px solid var(--border-color)',
                borderRadius: 'var(--radius-md)',
                color: 'var(--text-primary)',
                fontSize: '12px',
                fontWeight: 600,
                cursor: 'pointer',
                textAlign: 'center',
                transition: 'all var(--transition-fast)',
              }}
              onMouseEnter={(e) => {
                e.currentTarget.style.backgroundColor = 'var(--bg-hover)';
                e.currentTarget.style.borderColor = c.color;
              }}
              onMouseLeave={(e) => {
                e.currentTarget.style.backgroundColor = 'var(--bg-card)';
                e.currentTarget.style.borderColor = 'var(--border-color)';
              }}
            >
              {c.actionLabel}
            </button>
          </div>
        ))}
      </div>
    </div>
  );
}
