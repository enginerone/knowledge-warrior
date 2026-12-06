const express = require('express');
const db = require('../db');
const { ensureBattleLogsSchema } = require('../services/battleLogService');

const router = express.Router();

// GET /api/v1/leaderboard/global - Top 100 players (supports ?period=all|weekly|biome)
router.get('/global', async (req, res, next) => {
  try {
    await ensureBattleLogsSchema(db);

    const limit = Math.min(Math.max(1, parseInt(req.query.limit, 10) || 100), 100);
    const rawPeriod = String(req.query.period || 'all').trim().toLowerCase();
    const period = rawPeriod === 'weekly' || rawPeriod === 'biome' ? rawPeriod : 'all';

    let orderBySql = 'ranked.total_xp DESC, ranked.created_at ASC';
    let periodFilterSql = '';

    if (period === 'weekly') {
      periodFilterSql = 'AND (ranked.weekly_xp > 0 OR ranked.weekly_questions > 0)';
      orderBySql = 'ranked.weekly_xp DESC, ranked.weekly_correct DESC, ranked.total_xp DESC, ranked.created_at ASC';
    } else if (period === 'biome') {
      orderBySql =
        'ranked.total_subject_levels DESC, ranked.max_subject_level DESC, ranked.total_subject_points DESC, ranked.total_xp DESC, ranked.created_at ASC';
    }

    const result = await db.query(
      `WITH ranked AS (
         SELECT
           u.id,
           u.username,
           u.role,
           GREATEST(0, COALESCE(u.total_xp, 0))::int AS total_xp,
           GREATEST(1, COALESCE(u.current_level, 1))::int AS current_level,
           u.created_at,
           u.last_synced_at,
           COALESCE(all_stats.questions_answered, 0)::int AS questions_answered,
           COALESCE(all_stats.correct_answers, 0)::int AS correct_answers,
           LEAST(
             GREATEST(0, COALESCE(u.total_xp, 0)),
             COALESCE(bl_week.bl_xp, 0) + COALESCE(legacy_week.legacy_xp, 0)
           )::int AS weekly_xp,
           (COALESCE(bl_week.bl_questions, 0) + COALESCE(legacy_week.legacy_questions, 0))::int AS weekly_questions,
           (COALESCE(bl_week.bl_correct, 0) + COALESCE(legacy_week.legacy_correct, 0))::int AS weekly_correct,
           (COALESCE(biome_stats.sum_levels, 0) + GREATEST(0, 8 - COALESCE(biome_stats.row_count, 0)))::int AS total_subject_levels,
           GREATEST(1, COALESCE(biome_stats.max_level, 1))::int AS max_subject_level,
           COALESCE(biome_stats.active_biomes, 0)::int AS active_biomes_count,
           COALESCE(biome_stats.sum_points, 0)::int AS total_subject_points,
           COALESCE(biome_stats.top_subject, 'Programming') AS top_subject
         FROM users u
         LEFT JOIN (
           SELECT
             user_id,
             COUNT(*) AS questions_answered,
             COUNT(*) FILTER (WHERE was_correct = true) AS correct_answers
           FROM progress_logs
           GROUP BY user_id
         ) all_stats ON all_stats.user_id = u.id
         LEFT JOIN (
           SELECT user_id, MIN(created_at) AS first_bl_at
           FROM battle_logs
           GROUP BY user_id
         ) first_bl ON first_bl.user_id = u.id
         LEFT JOIN (
           SELECT
             user_id,
             COALESCE(SUM(xp_gained), 0) AS bl_xp,
             COALESCE(SUM(total_answers), 0) AS bl_questions,
             COALESCE(SUM(correct_answers), 0) AS bl_correct
           FROM battle_logs
           WHERE created_at >= NOW() - INTERVAL '7 days'
           GROUP BY user_id
         ) bl_week ON bl_week.user_id = u.id
         LEFT JOIN (
           SELECT
             pl.user_id,
             COALESCE(SUM(CASE WHEN pl.was_correct THEN GREATEST(5, COALESCE(q.xp_reward, 20)) ELSE 0 END), 0) AS legacy_xp,
             COUNT(*) AS legacy_questions,
             COUNT(*) FILTER (WHERE pl.was_correct = true) AS legacy_correct
           FROM progress_logs pl
           LEFT JOIN questions q ON q.id = pl.question_id
           LEFT JOIN (
             SELECT user_id, MIN(created_at) AS first_bl_at
             FROM battle_logs
             GROUP BY user_id
           ) fb ON fb.user_id = pl.user_id
           WHERE pl.answered_at >= NOW() - INTERVAL '7 days'
             AND (fb.first_bl_at IS NULL OR pl.answered_at < fb.first_bl_at)
           GROUP BY pl.user_id
         ) legacy_week ON legacy_week.user_id = u.id
         LEFT JOIN (
           SELECT
             sp.user_id,
             COUNT(*) AS row_count,
             SUM(sp.subject_level) AS sum_levels,
             MAX(sp.subject_level) AS max_level,
             COUNT(*) FILTER (WHERE sp.subject_level > 1 OR COALESCE(sp.subject_points, 0) > 0) AS active_biomes,
             SUM(COALESCE(sp.subject_points, 0)) AS sum_points,
             (ARRAY_AGG(sp.subject ORDER BY sp.subject_level DESC, COALESCE(sp.subject_points, 0) DESC, sp.subject ASC))[1] AS top_subject
           FROM user_subject_progress sp
           GROUP BY sp.user_id
         ) biome_stats ON biome_stats.user_id = u.id
         WHERE (u.role != 'admin' OR u.role IS NULL)
           AND COALESCE(u.is_banned, false) = false
       )
       SELECT
         ROW_NUMBER() OVER (ORDER BY ${orderBySql})::int AS rank,
         ranked.id,
         ranked.username,
         ranked.role,
         ranked.total_xp AS "totalXp",
         ranked.current_level AS "currentLevel",
         ranked.last_synced_at AS "lastSyncedAt",
         ranked.questions_answered AS "questionsAnswered",
         ranked.correct_answers AS "correctAnswers",
         ranked.weekly_xp AS "weeklyXp",
         ranked.weekly_questions AS "weeklyQuestions",
         ranked.weekly_correct AS "weeklyCorrect",
         ranked.total_subject_levels AS "totalSubjectLevels",
         ranked.max_subject_level AS "maxSubjectLevel",
         ranked.active_biomes_count AS "activeBiomesCount",
         ranked.total_subject_points AS "totalSubjectPoints",
         ranked.top_subject AS "topSubject"
       FROM ranked
       WHERE 1=1
         ${periodFilterSql}
       ORDER BY ${orderBySql}
       LIMIT $1`,
      [limit]
    );

    res.json({
      period,
      count: result.rows.length,
      leaderboard: result.rows,
    });
  } catch (err) {
    next(err);
  }
});

module.exports = router;
