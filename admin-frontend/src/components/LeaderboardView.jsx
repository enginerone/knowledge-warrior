import React, { useState, useEffect } from 'react';
import { api } from '../services/api';

const PERIOD_TABS = [
  { id: 'all', label: 'All-Time', description: 'Ranked by lifetime Total XP across all subjects.' },
  { id: 'weekly', label: 'Weekly', description: 'Ranked by XP earned during the last 7 days.' },
  { id: 'biome', label: 'Biome Masters', description: 'Ranked by combined progression levels across all 8 subject biomes.' },
];

export default function LeaderboardView() {
  const [period, setPeriod] = useState('all');
  const [leaderboard, setLeaderboard] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    async function loadLeaderboard() {
      setLoading(true);
      try {
        const data = await api.getLeaderboard(period);
        if (!cancelled) {
          setLeaderboard(data.leaderboard || []);
        }
      } catch (err) {
        console.error('Failed to load leaderboard:', err);
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    }
    loadLeaderboard();
    return () => {
      cancelled = true;
    };
  }, [period]);

  const activeMeta = PERIOD_TABS.find((t) => t.id === period) || PERIOD_TABS[0];

  return (
    <div>
      <div style={{
        marginBottom: '24px',
        display: 'flex',
        flexWrap: 'wrap',
        alignItems: 'center',
        justifyContent: 'space-between',
        gap: '16px',
      }}>
        <div>
          <h2 style={{ fontSize: '24px', fontWeight: 800, color: 'var(--text-primary)' }}>
            Global Warrior Leaderboard
          </h2>
          <p style={{ fontSize: '13px', color: 'var(--text-secondary)', marginTop: '4px' }}>
            {activeMeta.description}
          </p>
        </div>

        <div style={{ display: 'flex', gap: '8px', flexWrap: 'wrap' }}>
          {PERIOD_TABS.map((tab) => {
            const isActive = period === tab.id;
            return (
              <button
                key={tab.id}
                type="button"
                onClick={() => setPeriod(tab.id)}
                style={{
                  padding: '8px 16px',
                  borderRadius: 'var(--radius-md)',
                  border: isActive ? '1px solid var(--accent-primary)' : '1px solid var(--border-color)',
                  backgroundColor: isActive ? 'var(--accent-primary)' : 'var(--bg-surface)',
                  color: isActive ? '#ffffff' : 'var(--text-secondary)',
                  fontSize: '13px',
                  fontWeight: 700,
                  cursor: 'pointer',
                }}
              >
                {tab.label}
              </button>
            );
          })}
        </div>
      </div>

      <div style={{
        backgroundColor: 'var(--bg-surface)',
        border: '1px solid var(--border-color)',
        borderRadius: 'var(--radius-lg)',
        overflow: 'hidden',
        boxShadow: 'var(--shadow-sm)',
      }}>
        {loading ? (
          <div style={{ textAlign: 'center', padding: '60px 20px', color: 'var(--text-secondary)' }}>
            <div className="animate-spin" style={{
              display: 'inline-block',
              width: '28px',
              height: '28px',
              border: '3px solid var(--border-color)',
              borderTopColor: 'var(--accent-primary)',
              borderRadius: '50%',
              marginBottom: '10px',
            }}></div>
            <p>Loading leaderboard rankings...</p>
          </div>
        ) : leaderboard.length === 0 ? (
          <div style={{ textAlign: 'center', padding: '60px 20px', color: 'var(--text-secondary)' }}>
            <p style={{ fontSize: '16px', fontWeight: 600, color: 'var(--text-primary)' }}>
              {period === 'weekly' ? 'No battles recorded in the last 7 days.' : 'No player records synced yet.'}
            </p>
            <p style={{ fontSize: '13px', marginTop: '6px' }}>
              Players will appear here after clearing stages in the Unity client.
            </p>
          </div>
        ) : (
          <table style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left' }}>
            <thead>
              <tr style={{ backgroundColor: 'var(--bg-card)', borderBottom: '1px solid var(--border-color)' }}>
                <th style={{ padding: '14px 20px', fontSize: '12px', fontWeight: 700, color: 'var(--text-muted)', textTransform: 'uppercase' }}>Rank</th>
                <th style={{ padding: '14px 20px', fontSize: '12px', fontWeight: 700, color: 'var(--text-muted)', textTransform: 'uppercase' }}>Warrior</th>
                <th style={{ padding: '14px 20px', fontSize: '12px', fontWeight: 700, color: 'var(--text-muted)', textTransform: 'uppercase' }}>
                  {period === 'weekly' ? '7-Day Accuracy' : period === 'biome' ? 'Top Subject (Peak)' : 'Global Level'}
                </th>
                <th style={{ padding: '14px 20px', fontSize: '12px', fontWeight: 700, color: 'var(--text-muted)', textTransform: 'uppercase' }}>
                  {period === 'weekly' ? 'Weekly XP' : period === 'biome' ? 'Combined Biome Levels' : 'Total XP'}
                </th>
                <th style={{ padding: '14px 20px', fontSize: '12px', fontWeight: 700, color: 'var(--text-muted)', textTransform: 'uppercase' }}>Last Synced</th>
              </tr>
            </thead>
            <tbody>
              {leaderboard.map((player, idx) => {
                const weeklyAcc = player.weeklyQuestions > 0
                  ? Math.round((100 * player.weeklyCorrect) / player.weeklyQuestions)
                  : 0;
                return (
                  <tr
                    key={player.id}
                    style={{
                      borderBottom: '1px solid var(--border-color)',
                      transition: 'background-color var(--transition-fast)',
                    }}
                    onMouseEnter={(e) => { e.currentTarget.style.backgroundColor = 'var(--bg-hover)'; }}
                    onMouseLeave={(e) => { e.currentTarget.style.backgroundColor = 'transparent'; }}
                  >
                    <td style={{ padding: '16px 20px', fontWeight: 700, fontSize: '15px', color: idx < 3 ? 'var(--accent-warning-text)' : 'var(--text-secondary)' }}>
                      #{player.rank}
                    </td>
                    <td style={{ padding: '16px 20px', fontWeight: 600, color: 'var(--text-primary)' }}>
                      {player.username}
                    </td>
                    <td style={{ padding: '16px 20px' }}>
                      <span style={{
                        backgroundColor: 'var(--accent-primary-soft)',
                        color: 'var(--accent-primary)',
                        padding: '3px 8px',
                        borderRadius: 'var(--radius-sm)',
                        fontWeight: 700,
                        fontSize: '12px',
                      }}>
                        {period === 'weekly'
                          ? `${weeklyAcc}% (${player.weeklyCorrect || 0}/${player.weeklyQuestions || 0})`
                          : period === 'biome'
                            ? `${player.topSubject || 'Programming'} (Lv ${player.maxSubjectLevel || 1})`
                            : `Lv ${player.currentLevel}`}
                      </span>
                    </td>
                    <td style={{ padding: '16px 20px', fontWeight: 700, color: 'var(--accent-success)' }}>
                      {period === 'weekly'
                        ? `+${(player.weeklyXp || 0).toLocaleString()} XP`
                        : period === 'biome'
                          ? `${player.totalSubjectLevels || 8} / 800 Lv (${player.activeBiomesCount || 0}/8 active)`
                          : `${(player.totalXp || 0).toLocaleString()} XP`}
                    </td>
                    <td style={{ padding: '16px 20px', fontSize: '13px', color: 'var(--text-muted)' }}>
                      {player.lastSyncedAt ? new Date(player.lastSyncedAt).toLocaleString() : 'Just now'}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}
