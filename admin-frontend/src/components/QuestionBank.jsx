import React, { useState, useEffect } from 'react';
import { api } from '../services/api';
import { detectAnswerMismatch } from '../utils/questionAnswerAudit';

function deduplicateQuestions(list = []) {
  const seen = new Set();
  const unique = [];
  for (const q of list) {
    const norm = (q.question || q.questionText || '')
      .toLowerCase()
      .replace(/[^a-z0-9\s]/g, ' ')
      .replace(/\s+/g, ' ')
      .trim();
    if (!norm || seen.has(norm)) continue;
    seen.add(norm);
    unique.push(q);
  }
  return unique;
}

export default function QuestionBank({ biomes }) {
  const [questions, setQuestions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [subjectFilter, setSubjectFilter] = useState('');
  const [difficultyFilter, setDifficultyFilter] = useState('');
  const [searchQuery, setSearchQuery] = useState('');
  const [viewMode, setViewMode] = useState('grid');
  const [flaggedOnly, setFlaggedOnly] = useState(false);
  const [editingId, setEditingId] = useState(null);
  const [editForm, setEditForm] = useState({
    questionText: '',
    options: ['', '', '', ''],
    correctIndex: 0,
    explanation: '',
    difficulty: 1,
  });
  const [savingId, setSavingId] = useState(null);
  const [editError, setEditError] = useState('');

  const fetchQuestions = async () => {
    setLoading(true);
    try {
      const params = {};
      if (subjectFilter) params.subject = subjectFilter;
      if (difficultyFilter) params.difficulty = difficultyFilter;

      const data = await api.getQuestions(params);
      setQuestions(deduplicateQuestions(data.questions || []));
    } catch (err) {
      console.error('Failed to load questions:', err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchQuestions();
  }, [subjectFilter, difficultyFilter]);

  const mismatchMap = new Map();
  let flaggedCount = 0;
  for (const q of questions) {
    const audit = detectAnswerMismatch(q);
    mismatchMap.set(q.id, audit);
    if (audit.hasMismatch) flaggedCount += 1;
  }

  const filteredQuestions = questions.filter((q) => {
    if (flaggedOnly && !mismatchMap.get(q.id)?.hasMismatch) return false;
    if (!searchQuery) return true;
    const text = (q.question || q.questionText || '').toLowerCase();
    const explanation = (q.explanation || '').toLowerCase();
    return (
      text.includes(searchQuery.toLowerCase()) ||
      explanation.includes(searchQuery.toLowerCase())
    );
  });

  const startEditing = (q) => {
    const currentChoices = q.choices || q.options || ['', '', '', ''];
    setEditingId(q.id);
    setEditError('');
    setEditForm({
      questionText: q.question || q.questionText || '',
      options: [
        currentChoices[0] || '',
        currentChoices[1] || '',
        currentChoices[2] || '',
        currentChoices[3] || '',
      ],
      correctIndex: typeof q.correctIndex === 'number' ? q.correctIndex : 0,
      explanation: q.explanation || '',
      difficulty: q.difficulty || 1,
    });
  };

  const cancelEditing = () => {
    setEditingId(null);
    setEditError('');
  };

  const handleEditOptionChange = (idx, value) => {
    const nextOptions = [...editForm.options];
    nextOptions[idx] = value;
    setEditForm({ ...editForm, options: nextOptions });
  };

  const handleSaveEdit = async (id) => {
    const trimmedQuestion = editForm.questionText.trim();
    const normalizedOptions = editForm.options.map((opt) => opt.trim().replace(/\s+/g, ' '));

    if (trimmedQuestion.length < 5) {
      setEditError('Please enter the full question text before saving.');
      return;
    }
    if (normalizedOptions.some((opt) => opt.length === 0)) {
      setEditError('All four answer options are required.');
      return;
    }
    if (new Set(normalizedOptions.map((opt) => opt.toLowerCase())).size !== 4) {
      setEditError('All four answer options must be distinct.');
      return;
    }

    setSavingId(id);
    setEditError('');
    try {
      const payload = {
        questionText: trimmedQuestion,
        options: normalizedOptions,
        correctIndex: editForm.correctIndex,
        explanation: editForm.explanation.trim(),
        difficulty: Number(editForm.difficulty) || 1,
      };
      const res = await api.approveQuestion(id, payload);
      const updated = res.question || {};
      setQuestions((prev) =>
        prev.map((item) =>
          item.id === id
            ? {
                ...item,
                question: updated.questionText || payload.questionText,
                questionText: updated.questionText || payload.questionText,
                choices: updated.options || payload.options,
                options: updated.options || payload.options,
                correctIndex:
                  typeof updated.correctIndex === 'number'
                    ? updated.correctIndex
                    : payload.correctIndex,
                explanation:
                  updated.explanation !== undefined ? updated.explanation : payload.explanation,
                difficulty: updated.difficulty || payload.difficulty,
                xpReward: updated.xpReward || payload.difficulty * 20,
              }
            : item
        )
      );
      setEditingId(null);
    } catch (err) {
      setEditError(err.message || 'Failed to save changes.');
    } finally {
      setSavingId(null);
    }
  };

  const handleRemoveQuestion = async (id) => {
    if (!window.confirm('Remove this question from the active question bank?')) {
      return;
    }
    setSavingId(id);
    try {
      await api.rejectQuestion(id);
      setQuestions((prev) => prev.filter((item) => item.id !== id));
      if (editingId === id) {
        setEditingId(null);
      }
    } catch (err) {
      console.error('Failed to remove question:', err);
    } finally {
      setSavingId(null);
    }
  };

  return (
    <div style={{ width: '100%' }}>
      <div
        style={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          marginBottom: '20px',
          flexWrap: 'wrap',
          gap: '16px',
        }}
      >
        <div>
          <h2 style={{ fontSize: '24px', fontWeight: 800, color: 'var(--text-primary)' }}>
            📚 Active Question Bank ({filteredQuestions.length})
          </h2>
          <p style={{ fontSize: '13px', color: 'var(--text-secondary)', marginTop: '4px' }}>
            All unique, approved questions deployed to the game.
          </p>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: '12px', flexWrap: 'wrap' }}>
          <div
            style={{
              display: 'inline-flex',
              backgroundColor: 'var(--bg-surface)',
              border: '1px solid var(--border-color)',
              borderRadius: 'var(--radius-md)',
              padding: '3px',
            }}
          >
            <button
              type="button"
              onClick={() => setViewMode('grid')}
              style={{
                padding: '6px 12px',
                fontSize: '12px',
                fontWeight: 600,
                border: 'none',
                borderRadius: 'var(--radius-sm)',
                cursor: 'pointer',
                backgroundColor: viewMode === 'grid' ? 'var(--accent-primary)' : 'transparent',
                color: viewMode === 'grid' ? '#ffffff' : 'var(--text-secondary)',
              }}
            >
              2-Col Grid
            </button>
            <button
              type="button"
              onClick={() => setViewMode('list')}
              style={{
                padding: '6px 12px',
                fontSize: '12px',
                fontWeight: 600,
                border: 'none',
                borderRadius: 'var(--radius-sm)',
                cursor: 'pointer',
                backgroundColor: viewMode === 'list' ? 'var(--accent-primary)' : 'transparent',
                color: viewMode === 'list' ? '#ffffff' : 'var(--text-secondary)',
              }}
            >
              Full Width
            </button>
          </div>
        </div>
      </div>

      {/* Filter Bar */}
      <div
        style={{
          backgroundColor: 'var(--bg-surface)',
          border: '1px solid var(--border-color)',
          borderRadius: 'var(--radius-lg)',
          padding: '16px 20px',
          marginBottom: '20px',
          display: 'flex',
          gap: '14px',
          flexWrap: 'wrap',
        }}
      >
        <div style={{ flex: '1 1 280px' }}>
          <input
            type="text"
            placeholder="Search questions or lesson topics..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            style={{
              width: '100%',
              padding: '9px 14px',
              backgroundColor: 'var(--bg-card)',
              border: '1px solid var(--border-color)',
              borderRadius: 'var(--radius-md)',
              color: 'var(--text-primary)',
              fontSize: '13px',
              outline: 'none',
            }}
          />
        </div>

        <div style={{ width: '210px' }}>
          <select
            value={subjectFilter}
            onChange={(e) => setSubjectFilter(e.target.value)}
            style={{
              width: '100%',
              padding: '9px 12px',
              backgroundColor: 'var(--bg-card)',
              border: '1px solid var(--border-color)',
              borderRadius: 'var(--radius-md)',
              color: 'var(--text-primary)',
              fontSize: '13px',
              outline: 'none',
            }}
          >
            <option value="">All Subjects (Biomes)</option>
            {(biomes || []).map((b) => (
              <option key={b.id} value={b.slug}>
                {b.name}
              </option>
            ))}
          </select>
        </div>

        <div style={{ width: '190px' }}>
          <select
            value={difficultyFilter}
            onChange={(e) => setDifficultyFilter(e.target.value)}
            style={{
              width: '100%',
              padding: '9px 12px',
              backgroundColor: 'var(--bg-card)',
              border: '1px solid var(--border-color)',
              borderRadius: 'var(--radius-md)',
              color: 'var(--text-primary)',
              fontSize: '13px',
              outline: 'none',
            }}
          >
            <option value="">All Difficulty Tiers</option>
            <option value="1">Tier 1 (Beginner)</option>
            <option value="2">Tier 2 (Intermediate)</option>
            <option value="3">Tier 3 (Advanced)</option>
            <option value="4">Tier 4 (Expert)</option>
          </select>
        </div>

        <button
          type="button"
          onClick={() => setFlaggedOnly((prev) => !prev)}
          style={{
            padding: '9px 14px',
            borderRadius: 'var(--radius-md)',
            border: flaggedOnly
              ? '1px solid var(--accent-warning)'
              : '1px solid var(--border-color)',
            backgroundColor: flaggedOnly
              ? 'var(--accent-warning)'
              : 'var(--bg-card)',
            color: flaggedOnly ? '#0f172a' : 'var(--text-primary)',
            fontSize: '13px',
            fontWeight: 600,
            cursor: 'pointer',
          }}
        >
          {flaggedOnly ? 'Show All' : `Flagged Mismatches (${flaggedCount})`}
        </button>
      </div>

      {/* Question Cards */}
      {loading ? (
        <div style={{ textAlign: 'center', padding: '60px 20px', color: 'var(--text-secondary)' }}>
          <div
            className="animate-spin"
            style={{
              display: 'inline-block',
              width: '28px',
              height: '28px',
              border: '3px solid var(--border-color)',
              borderTopColor: 'var(--accent-primary)',
              borderRadius: '50%',
              marginBottom: '10px',
            }}
          ></div>
          <p>Loading question bank...</p>
        </div>
      ) : filteredQuestions.length === 0 ? (
        <div
          style={{
            textAlign: 'center',
            padding: '60px 20px',
            backgroundColor: 'var(--bg-surface)',
            borderRadius: 'var(--radius-lg)',
            border: '1px solid var(--border-color)',
          }}
        >
          <p style={{ fontSize: '16px', color: 'var(--text-primary)', fontWeight: 600 }}>
            No questions found matching your filter criteria.
          </p>
        </div>
      ) : (
        <div
          style={{
            display: 'grid',
            gridTemplateColumns:
              viewMode === 'grid' ? 'repeat(auto-fill, minmax(520px, 1fr))' : '1fr',
            gap: '16px',
            width: '100%',
          }}
        >
          {filteredQuestions.map((q) => {
            const choices = q.choices || q.options || [];
            const mismatch = mismatchMap.get(q.id) || { hasMismatch: false, suggestedIndex: null };
            const isEditing = editingId === q.id;
            const isSaving = savingId === q.id;
            const diffColor =
              q.difficulty === 1
                ? 'var(--accent-success)'
                : q.difficulty === 2
                  ? 'var(--accent-warning)'
                  : q.difficulty === 3
                    ? 'var(--accent-danger)'
                    : 'var(--accent-purple)';

            return (
              <div
                key={q.id}
                style={{
                  backgroundColor: 'var(--bg-surface)',
                  border: mismatch.hasMismatch
                    ? '1px solid var(--accent-warning)'
                    : '1px solid var(--border-color)',
                  borderRadius: 'var(--radius-lg)',
                  padding: '20px 24px',
                  boxShadow: 'var(--shadow-sm)',
                  display: 'flex',
                  flexDirection: 'column',
                  justifyContent: 'space-between',
                }}
              >
                {isEditing ? (
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '12px' }}>
                    <div
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        gap: '10px',
                        flexWrap: 'wrap',
                      }}
                    >
                      <span style={{ fontSize: '12px', fontWeight: 700, color: 'var(--text-secondary)' }}>
                        Editing {q.subject} {q.topic ? `> ${q.topic}` : ''}
                      </span>
                      <select
                        value={editForm.difficulty}
                        onChange={(e) =>
                          setEditForm({ ...editForm, difficulty: Number(e.target.value) })
                        }
                        style={{
                          padding: '6px 10px',
                          backgroundColor: 'var(--bg-card)',
                          border: '1px solid var(--border-color)',
                          borderRadius: 'var(--radius-md)',
                          color: 'var(--text-primary)',
                          fontSize: '12px',
                          outline: 'none',
                        }}
                      >
                        <option value={1}>Tier 1 (Beginner)</option>
                        <option value={2}>Tier 2 (Intermediate)</option>
                        <option value={3}>Tier 3 (Advanced)</option>
                        <option value={4}>Tier 4 (Expert)</option>
                      </select>
                    </div>

                    <div>
                      <label
                        style={{
                          display: 'block',
                          fontSize: '12px',
                          fontWeight: 600,
                          color: 'var(--text-secondary)',
                          marginBottom: '4px',
                        }}
                      >
                        Question Text
                      </label>
                      <textarea
                        rows={2}
                        value={editForm.questionText}
                        onChange={(e) =>
                          setEditForm({ ...editForm, questionText: e.target.value })
                        }
                        placeholder="Enter the question prompt"
                        style={{
                          width: '100%',
                          padding: '8px 12px',
                          backgroundColor: 'var(--bg-card)',
                          border: '1px solid var(--border-color)',
                          borderRadius: 'var(--radius-md)',
                          color: 'var(--text-primary)',
                          fontSize: '14px',
                          outline: 'none',
                        }}
                      />
                    </div>

                    <div>
                      <label
                        style={{
                          display: 'block',
                          fontSize: '12px',
                          fontWeight: 600,
                          color: 'var(--text-secondary)',
                          marginBottom: '6px',
                        }}
                      >
                        Options (Select the radio button for the right answer)
                      </label>
                      <div
                        style={{
                          display: 'grid',
                          gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))',
                          gap: '8px',
                        }}
                      >
                        {editForm.options.map((opt, idx) => (
                          <div
                            key={idx}
                            style={{
                              display: 'flex',
                              alignItems: 'center',
                              gap: '8px',
                              padding: '7px 10px',
                              backgroundColor: 'var(--bg-card)',
                              borderRadius: 'var(--radius-md)',
                              border:
                                editForm.correctIndex === idx
                                  ? '1px solid var(--accent-success)'
                                  : '1px solid var(--border-color)',
                            }}
                          >
                            <input
                              type="radio"
                              name={`bank-correct-${q.id}`}
                              checked={editForm.correctIndex === idx}
                              onChange={() =>
                                setEditForm({ ...editForm, correctIndex: idx })
                              }
                              style={{ cursor: 'pointer' }}
                            />
                            <span style={{ fontSize: '12px', fontWeight: 700, color: 'var(--text-secondary)' }}>
                              {String.fromCharCode(65 + idx)}.
                            </span>
                            <input
                              type="text"
                              value={opt}
                              onChange={(e) => handleEditOptionChange(idx, e.target.value)}
                              placeholder="Enter answer option text"
                              style={{
                                width: '100%',
                                background: 'transparent',
                                border: 'none',
                                color: 'var(--text-primary)',
                                fontSize: '13px',
                                outline: 'none',
                              }}
                            />
                          </div>
                        ))}
                      </div>
                    </div>

                    <div>
                      <label
                        style={{
                          display: 'block',
                          fontSize: '12px',
                          fontWeight: 600,
                          color: 'var(--text-secondary)',
                          marginBottom: '4px',
                        }}
                      >
                        Explanation
                      </label>
                      <textarea
                        rows={2}
                        value={editForm.explanation}
                        onChange={(e) =>
                          setEditForm({ ...editForm, explanation: e.target.value })
                        }
                        placeholder="Enter a clear explanation for why the selected option is right"
                        style={{
                          width: '100%',
                          padding: '8px 12px',
                          backgroundColor: 'var(--bg-card)',
                          border: '1px solid var(--border-color)',
                          borderRadius: 'var(--radius-md)',
                          color: 'var(--text-primary)',
                          fontSize: '13px',
                          outline: 'none',
                        }}
                      />
                    </div>

                    {editError && (
                      <p style={{ fontSize: '12px', color: 'var(--accent-danger)', fontWeight: 600 }}>
                        {editError}
                      </p>
                    )}

                    <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '8px' }}>
                      <button
                        type="button"
                        onClick={cancelEditing}
                        disabled={isSaving}
                        style={{
                          padding: '7px 14px',
                          fontSize: '12px',
                          fontWeight: 600,
                          borderRadius: 'var(--radius-md)',
                          border: '1px solid var(--border-color)',
                          backgroundColor: 'var(--bg-card)',
                          color: 'var(--text-secondary)',
                          cursor: 'pointer',
                        }}
                      >
                        Cancel
                      </button>
                      <button
                        type="button"
                        onClick={() => handleSaveEdit(q.id)}
                        disabled={isSaving}
                        style={{
                          padding: '7px 14px',
                          fontSize: '12px',
                          fontWeight: 600,
                          borderRadius: 'var(--radius-md)',
                          border: 'none',
                          backgroundColor: 'var(--accent-success)',
                          color: '#ffffff',
                          cursor: 'pointer',
                        }}
                      >
                        {isSaving ? 'Saving...' : 'Save Changes'}
                      </button>
                    </div>
                  </div>
                ) : (
                  <>
                    <div>
                      <div
                        style={{
                          display: 'flex',
                          justifyContent: 'space-between',
                          alignItems: 'center',
                          marginBottom: '12px',
                          flexWrap: 'wrap',
                          gap: '8px',
                        }}
                      >
                        <div style={{ display: 'flex', alignItems: 'center', gap: '8px', flexWrap: 'wrap' }}>
                          <span
                            style={{
                              fontSize: '11px',
                              fontWeight: 700,
                              color: diffColor,
                              border: `1px solid ${diffColor}`,
                              padding: '2px 7px',
                              borderRadius: 'var(--radius-full)',
                            }}
                          >
                            Tier {q.difficulty}
                          </span>
                          {mismatch.hasMismatch && (
                            <span
                              style={{
                                fontSize: '11px',
                                fontWeight: 700,
                                color: '#0f172a',
                                backgroundColor: 'var(--accent-warning)',
                                padding: '2px 8px',
                                borderRadius: 'var(--radius-full)',
                              }}
                            >
                              Check Answer
                            </span>
                          )}
                          <span style={{ fontSize: '12px', fontWeight: 600, color: 'var(--text-secondary)' }}>
                            {q.subject} {q.topic ? `> ${q.topic}` : ''}
                          </span>
                        </div>
                        <span style={{ fontSize: '12px', color: 'var(--accent-primary)', fontWeight: 600 }}>
                          +{q.xpReward || q.difficulty * 20} XP
                        </span>
                      </div>

                      <h4
                        style={{
                          fontSize: '15px',
                          fontWeight: 600,
                          color: 'var(--text-primary)',
                          marginBottom: '14px',
                        }}
                      >
                        {q.question || q.questionText}
                      </h4>

                      <div
                        style={{
                          display: 'grid',
                          gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
                          gap: '8px',
                          marginBottom: '12px',
                        }}
                      >
                        {choices.map((c, idx) => {
                          const isCorrect = idx === q.correctIndex;
                          return (
                            <div
                              key={idx}
                              style={{
                                padding: '8px 12px',
                                borderRadius: 'var(--radius-md)',
                                backgroundColor: isCorrect
                                  ? 'var(--accent-success-soft)'
                                  : 'var(--bg-card)',
                                border: isCorrect
                                  ? '1px solid var(--accent-success)'
                                  : '1px solid var(--border-color)',
                                fontSize: '13px',
                                color: isCorrect ? 'var(--accent-success-text)' : 'var(--text-secondary)',
                                fontWeight: isCorrect ? 600 : 400,
                              }}
                            >
                              <span style={{ fontWeight: 700, marginRight: '6px' }}>
                                {String.fromCharCode(65 + idx)}.
                              </span>
                              {c}
                            </div>
                          );
                        })}
                      </div>
                    </div>

                    <div
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'flex-end',
                        gap: '12px',
                        marginTop: '4px',
                        flexWrap: 'wrap',
                      }}
                    >
                      {q.explanation ? (
                        <p
                          style={{
                            flex: '1 1 260px',
                            fontSize: '12px',
                            color: 'var(--text-muted)',
                            borderLeft: '2px solid var(--border-color)',
                            paddingLeft: '8px',
                          }}
                        >
                          💡 {q.explanation}
                        </p>
                      ) : (
                        <div />
                      )}

                      <div style={{ display: 'flex', gap: '8px' }}>
                        <button
                          type="button"
                          onClick={() => startEditing(q)}
                          disabled={isSaving}
                          style={{
                            padding: '6px 12px',
                            fontSize: '12px',
                            fontWeight: 600,
                            borderRadius: 'var(--radius-md)',
                            border: '1px solid var(--border-color)',
                            backgroundColor: 'var(--bg-card)',
                            color: 'var(--text-primary)',
                            cursor: 'pointer',
                          }}
                        >
                          Edit
                        </button>
                        <button
                          type="button"
                          onClick={() => handleRemoveQuestion(q.id)}
                          disabled={isSaving}
                          style={{
                            padding: '6px 12px',
                            fontSize: '12px',
                            fontWeight: 600,
                            borderRadius: 'var(--radius-md)',
                            border: '1px solid var(--accent-danger)',
                            backgroundColor: 'transparent',
                            color: 'var(--accent-danger)',
                            cursor: 'pointer',
                          }}
                        >
                          Remove
                        </button>
                      </div>
                    </div>
                  </>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
