const jwt = require('jsonwebtoken');
const { verifyActiveSession } = require('../services/sessionService');

const JWT_SECRET = process.env.JWT_SECRET || 'knowledge_warrior_fallback_secret_key';

async function authenticateToken(req, res, next) {
  const authHeader = req.headers['authorization'];
  const token = authHeader && authHeader.split(' ')[1]; // Bearer <token>

  if (!token) {
    return res.status(401).json({
      error: 'Authentication token required',
      code: 'SESSION_INVALID',
    });
  }

  let decoded;
  try {
    decoded = jwt.verify(token, JWT_SECRET);
  } catch (err) {
    return res.status(401).json({
      error: 'Invalid or expired session. Please sign in again.',
      code: 'SESSION_INVALID',
    });
  }

  try {
    const check = await verifyActiveSession(decoded.id, decoded.sessionId);
    if (!check.valid) {
      return res.status(check.status).json({
        error: check.error,
        code: check.code,
      });
    }
    req.user = decoded;
    next();
  } catch (err) {
    next(err);
  }
}

async function optionalToken(req, res, next) {
  const authHeader = req.headers['authorization'];
  const token = authHeader && authHeader.split(' ')[1];

  if (!token) {
    req.user = null;
    return next();
  }

  let decoded;
  try {
    decoded = jwt.verify(token, JWT_SECRET);
  } catch (err) {
    return res.status(401).json({
      error: 'Invalid or expired session. Please sign in again.',
      code: 'SESSION_INVALID',
    });
  }

  try {
    const check = await verifyActiveSession(decoded.id, decoded.sessionId);
    if (!check.valid) {
      return res.status(check.status).json({
        error: check.error,
        code: check.code,
      });
    }
    req.user = decoded;
    next();
  } catch (err) {
    next(err);
  }
}

function requireAdmin(req, res, next) {
  if (!req.user || req.user.role !== 'admin') {
    return res.status(403).json({ error: 'Admin privileges required' });
  }
  next();
}

module.exports = {
  authenticateToken,
  optionalToken,
  requireAdmin,
  JWT_SECRET,
};
