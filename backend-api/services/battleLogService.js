const db = require('../db');

let schemaInitialized = false;

async function ensureBattleLogsSchema(queryable = db) {
  if (schemaInitialized) return;
  try {
    await queryable.query(`
      CREATE TABLE IF NOT EXISTS battle_logs (
        id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
        user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
        subject VARCHAR(100) NOT NULL,
        stage_index SMALLINT DEFAULT 0,
        is_boss BOOLEAN DEFAULT FALSE,
        victory BOOLEAN NOT NULL DEFAULT FALSE,
        xp_gained INT NOT NULL DEFAULT 0,
        coins_earned INT NOT NULL DEFAULT 0,
        correct_answers INT NOT NULL DEFAULT 0,
        total_answers INT NOT NULL DEFAULT 0,
        created_at TIMESTAMPTZ DEFAULT NOW()
      );
      CREATE INDEX IF NOT EXISTS idx_battle_logs_user_created ON battle_logs(user_id, created_at DESC);
      CREATE INDEX IF NOT EXISTS idx_battle_logs_created ON battle_logs(created_at DESC);
    `);
    schemaInitialized = true;
  } catch (err) {
    schemaInitialized = false;
    throw err;
  }
}

async function recordBattleLog(
  client,
  { userId, subject, stageIndex, isBoss, victory, xpGained, coinsEarned, correctAnswers, totalAnswers }
) {
  await ensureBattleLogsSchema(client);
  await client.query(
    `INSERT INTO battle_logs (
       user_id, subject, stage_index, is_boss, victory,
       xp_gained, coins_earned, correct_answers, total_answers, created_at
     )
     VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, NOW())`,
    [
      userId,
      subject,
      stageIndex,
      Boolean(isBoss),
      Boolean(victory),
      Math.max(0, parseInt(xpGained, 10) || 0),
      Math.max(0, parseInt(coinsEarned, 10) || 0),
      Math.max(0, parseInt(correctAnswers, 10) || 0),
      Math.max(0, parseInt(totalAnswers, 10) || 0),
    ]
  );
}

module.exports = {
  ensureBattleLogsSchema,
  recordBattleLog,
};
