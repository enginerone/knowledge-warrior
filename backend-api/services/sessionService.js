const crypto = require('crypto');
const jwt = require('jsonwebtoken');
const db = require('../db');

const SESSION_REPLACED_MESSAGE =
  'You were signed out because this account was logged in on another device. Please sign in again.';

let sessionColumnEnsured = false;

async function ensureSessionColumn(queryable = db) {
  if (sessionColumnEnsured) return;
  const colCheck = await queryable.query(
    `SELECT 1
     FROM information_schema.columns
     WHERE table_schema = 'public'
       AND table_name = 'users'
       AND column_name = 'active_session_token'
     LIMIT 1`
  );
  if (colCheck.rows.length === 0) {
    await queryable.query('ALTER TABLE users ADD COLUMN IF NOT EXISTS active_session_token VARCHAR(128);');
  }
  sessionColumnEnsured = true;
}

function createSessionToken() {
  return crypto.randomBytes(32).toString('hex');
}

async function issueUserSession(queryable, user, jwtSecret) {
  await ensureSessionColumn(queryable);
  const sessionId = createSessionToken();

  await queryable.query(
    `UPDATE users
     SET active_session_token = $1,
         last_synced_at = NOW(),
         last_active_at = NOW()
     WHERE id = $2`,
    [sessionId, user.id]
  );

  const token = jwt.sign(
    {
      id: user.id,
      username: user.username,
      role: user.role,
      sessionId,
    },
    jwtSecret,
    { expiresIn: '30d' }
  );

  return { token, sessionId };
}

async function revokeUserSession(queryable, userId) {
  if (!userId) return;
  await ensureSessionColumn(queryable);
  await queryable.query('UPDATE users SET active_session_token = NULL WHERE id = $1', [userId]);
}

async function verifyActiveSession(userId, sessionId) {
  await ensureSessionColumn();
  const result = await db.query(
    `SELECT active_session_token,
            COALESCE(is_banned, false) AS is_banned
     FROM users
     WHERE id = $1
     LIMIT 1`,
    [userId]
  );

  if (result.rows.length === 0) {
    return {
      valid: false,
      status: 401,
      code: 'SESSION_INVALID',
      error: 'Account not found. Please sign in again.',
    };
  }

  const row = result.rows[0];
  if (row.is_banned) {
    return {
      valid: false,
      status: 403,
      code: 'ACCOUNT_BANNED',
      error: 'This account has been banned (disabled) by an administrator.',
    };
  }

  if (!sessionId || !row.active_session_token || row.active_session_token !== sessionId) {
    return {
      valid: false,
      status: 401,
      code: 'SESSION_REPLACED',
      error: SESSION_REPLACED_MESSAGE,
    };
  }

  return { valid: true };
}

module.exports = {
  SESSION_REPLACED_MESSAGE,
  ensureSessionColumn,
  createSessionToken,
  issueUserSession,
  revokeUserSession,
  verifyActiveSession,
};
