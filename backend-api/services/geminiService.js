const { GoogleGenerativeAI } = require('@google/generative-ai');
const { filterUniqueQuestions } = require('./questionDeduplicator');
const { resolveAndValidateQuestion } = require('./questionValidator');

const DEFAULT_FALLBACK_MODELS = [
  'gemini-3.5-flash-lite',
  'gemini-flash-lite-latest',
  'gemini-3.1-flash-lite',
  'gemini-3.5-flash',
  'gemini-3.8-flash',
  'gemini-3.7-flash',
  'gemini-2.5-flash',
];

const MODEL_TIMEOUT_MS = 18000;

/**
 * Builds the ordered list of Gemini models to attempt.
 */
function getCandidateModels() {
  const configured = process.env.GEMINI_MODEL ? process.env.GEMINI_MODEL.trim() : '';
  if (!configured) {
    return [...DEFAULT_FALLBACK_MODELS];
  }
  return [configured, ...DEFAULT_FALLBACK_MODELS.filter((m) => m !== configured)];
}


 //Shuffles an array and returns a new array with the updated correct index.
 
function shuffleOptions(options, originalCorrectIndex) {
  const correctOptionText = options[originalCorrectIndex];
  const items = [...options];

  for (let i = items.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [items[i], items[j]] = [items[j], items[i]];
  }

  const newCorrectIndex = items.indexOf(correctOptionText);
  return {
    options: items,
    correctIndex: newCorrectIndex >= 0 ? newCorrectIndex : 0,
  };
}

/**
 * Validates a single question object against the ingestion schema.
 */
function validateQuestion(q) {
  return resolveAndValidateQuestion(q).valid;
}

/**
 * Parses, sanitizes, and deduplicates raw LLM JSON response text into validated question objects.
 */
function parseAndSanitizeQuestions(responseText, defaultDifficulty, existingQuestions = []) {
  let parsed = [];
  try {
    parsed = JSON.parse(responseText);
  } catch (err) {
    const match = responseText.match(/\[[\s\S]*\]/);
    if (match) {
      parsed = JSON.parse(match[0]);
    } else {
      throw new Error(`Failed to parse Gemini output as JSON: ${err.message}`);
    }
  }

  if (!Array.isArray(parsed)) {
    throw new Error('LLM did not return a JSON array');
  }

  const sanitized = [];
  for (const item of parsed) {
    const checked = resolveAndValidateQuestion(item);
    if (!checked.valid) {
      console.warn(`⚠️ Discarded invalid question from LLM output (${checked.reason}):`, item);
      continue;
    }

    const resolvedDifficulty = item.difficulty || defaultDifficulty;
    const validTypes = ['multiple_choice', 'true_false', 'fill_blank', 'ordering', 'spot_bug'];
    const rawType = typeof item.questionType === 'string' ? item.questionType.trim().toLowerCase() : 'multiple_choice';
    const resolvedType = validTypes.includes(rawType) ? rawType : 'multiple_choice';

    const finalChoiceSet = resolvedType === 'true_false'
      ? { options: ['True', 'False'], correctIndex: checked.correctIndex === 1 ? 1 : 0 }
      : shuffleOptions(checked.options, checked.correctIndex);

    sanitized.push({
      questionType: resolvedType,
      questionText: checked.questionText,
      options: finalChoiceSet.options,
      correctIndex: finalChoiceSet.correctIndex,
      explanation: checked.explanation,
      difficulty: resolvedDifficulty,
      xpReward: resolvedDifficulty * 20,
    });
  }

  const { uniqueQuestions, skippedDuplicates } = filterUniqueQuestions(sanitized, existingQuestions);
  if (skippedDuplicates.length > 0) {
    console.info(`ℹ️ Filtered out ${skippedDuplicates.length} duplicate question(s) from LLM output.`);
  }

  return uniqueQuestions;
}

/**
 * Calls a single Gemini model with an AbortController timeout so congested endpoints fail fast.
 */
async function callModelWithTimeout(genAI, modelName, prompt, timeoutMs) {
  const model = genAI.getGenerativeModel({
    model: modelName,
    generationConfig: {
      responseMimeType: 'application/json',
      temperature: 0.35,
    },
  });

  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const result = await model.generateContent(prompt, { signal: controller.signal });
    return result.response.text();
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Generates RPG multiple-choice questions from educational text using Gemini with multi-model failover.
 * @param {string} textContent - Textbook excerpt
 * @param {object} options - { count: 5, topic: 'Data Structures', difficulty: 2, existingQuestions: [] }
 * @returns {Promise<Array>}
 */
async function generateQuestionsFromText(textContent, options = {}) {
  const apiKey = process.env.GEMINI_API_KEY;
  if (!apiKey) {
    throw new Error('GEMINI_API_KEY is not configured in environment variables');
  }

  const genAI = new GoogleGenerativeAI(apiKey);
  const count = options.count || 5;
  const topic = options.topic || 'General Computer Science';
  const difficulty = options.difficulty || 2;
  const existingQuestions = Array.isArray(options.existingQuestions) ? options.existingQuestions : [];

  const exclusionBlock =
    existingQuestions.length > 0
      ? `\nExisting Questions in Database (DO NOT repeat, rephrase, or duplicate any of these questions):\n${existingQuestions
          .slice(0, 50)
          .map((qText, idx) => `${idx + 1}. ${qText}`)
          .join('\n')}\n`
      : '';

  const prompt = `
You are a senior computer science educator and game designer for the educational RPG "Knowledge Warrior".
Your task is to analyze the following textbook excerpt and generate ${count} distinct, non-repeating, high-quality multiple-choice questions for grade 11+ students on the topic "${topic}".

Guidelines:
1. Each question must test conceptual comprehension or code tracing (Bloom's Taxonomy Level 2 or 3).
2. Every generated question must cover a unique sub-concept from the excerpt and must NOT repeat or closely paraphrase any other question in this batch or in the Existing Questions list.
3. Exactly 4 distinct options per question.
4. Distractors must represent common student misconceptions such as off-by-one errors or confusing average-case with worst-case complexity.
5. Set "correctAnswer" to the exact verbatim string of the right option from "options", and set "correctIndex" using 0-based indexing (0 = first option, 1 = second option, 2 = third option, 3 = fourth option) matching the exact position of "correctAnswer" in "options".
6. Provide a clear, educational explanation (max 2 sentences) explaining why "correctAnswer" is right.
7. Difficulty should be set to ${difficulty} (1 = Beginner Levels 1-15, 2 = Intermediate Levels 16-30, 3 = Advanced Levels 31-60, 4 = Expert Levels 61-100).
8. xpReward should be ${difficulty * 20}.
9. Return ONLY a valid JSON array conforming to this schema without Markdown fences:

[
  {
    "questionText": "Question text here?",
    "options": ["Option A", "Option B", "Option C", "Option D"],
    "correctAnswer": "Option A",
    "correctIndex": 0,
    "explanation": "Clear explanation of why Option A is correct.",
    "difficulty": ${difficulty},
    "xpReward": ${difficulty * 20}
  }
]
${exclusionBlock}
Textbook Excerpt:
${textContent.slice(0, 10000)}
`;

  const candidateModels = getCandidateModels();
  const errors = [];

  for (const modelName of candidateModels) {
    try {
      const responseText = await callModelWithTimeout(genAI, modelName, prompt, MODEL_TIMEOUT_MS);
      const questions = parseAndSanitizeQuestions(responseText, difficulty, existingQuestions);
      if (questions.length > 0) {
        return questions.slice(0, count);
      }
      throw new Error(`Model ${modelName} returned 0 unique valid questions`);
    } catch (err) {
      const statusInfo = err.status ? ` [HTTP ${err.status}]` : '';
      const reason = err.name === 'AbortError'
        ? `timed out after ${MODEL_TIMEOUT_MS}ms`
        : err.message;
      console.warn(`⚠️ Gemini model "${modelName}" failed${statusInfo}: ${reason}. Trying next fallback model...`);
      errors.push(`${modelName}: ${reason}`);
    }
  }

  throw new Error(
    `All Gemini models in fallback chain failed due to high demand or network errors (${errors.join(' | ')})`
  );
}

/**
 * Generates strictly subject-specific, non-repeating subject questions for a given subject,
 * topic, and difficulty tier without requiring a PDF upload.
 */
async function generateSubjectQuestions(options = {}) {
  const apiKey = process.env.GEMINI_API_KEY;
  if (!apiKey) {
    throw new Error('GEMINI_API_KEY is not configured in environment variables');
  }

  const genAI = new GoogleGenerativeAI(apiKey);
  const subject = (options.subject || 'Programming').trim();
  const topic = (options.topic || subject).trim();
  const difficulty = Math.max(1, Math.min(4, parseInt(options.difficulty, 10) || 1));
  const count = Math.max(1, Math.min(15, parseInt(options.count, 10) || 8));
  const existingQuestions = Array.isArray(options.existingQuestions) ? options.existingQuestions : [];

  const tierDescription = {
    1: 'Beginner Tier (Levels 1-15): very approachable introductory concepts, everyday terminology, simple syntax recognition, and gentle foundational checks suitable for first-time learners (avoid obscure protocol internals or trick edge cases)',
    2: 'Intermediate Tier (Levels 16-30): applied problem solving, short code tracing, and standard practical mechanisms',
    3: 'Advanced Tier (Levels 31-60): architectural trade-offs, performance analysis, and subtle edge cases',
    4: 'Expert Tier (Levels 61-100): deep internals, distributed or low-level behavior, and complex debugging',
  }[difficulty];

  const exclusionBlock =
    existingQuestions.length > 0
      ? `\nExisting Questions for ${subject} (DO NOT repeat, rephrase, or overlap with any of these):\n${existingQuestions
          .slice(-80)
          .map((qText, idx) => `${idx + 1}. ${qText}`)
          .join('\n')}\n`
      : '';

  const prompt = `
You are a senior computer science educator writing lesson questions for the educational RPG "Knowledge Warrior".
Generate ${count} completely unique, strictly subject-specific combat questions EXCLUSIVELY for the subject "${subject}" (focusing on "${topic}" and closely related subtopics within "${subject}").

Strict Requirements:
1. Every question MUST belong strictly to "${subject}" and match ${tierDescription}. Never include questions from unrelated subjects.
2. Mix questionType values across: "multiple_choice", "true_false", "fill_blank", "ordering", and "spot_bug".
3. For "true_false" questions, set "options" to exactly ["True", "False"] and set "correctIndex" to 0 (True) or 1 (False). For all other question types, include exactly 4 distinct non-empty string options in "options".
4. Set "correctAnswer" to the exact verbatim string of the right option from "options", and set "correctIndex" using 0-based indexing (0 = first option, 1 = second option, 2 = third option, 3 = fourth option) matching the exact position of "correctAnswer" in "options".
5. Never repeat or closely paraphrase any question in this batch or in the Existing Questions list below.
6. Provide a clear, accurate 1-2 sentence "explanation" explaining why "correctAnswer" is right.
7. Return ONLY a valid JSON array matching this schema with no Markdown fences:

[
  {
    "questionType": "multiple_choice",
    "questionText": "Question prompt strictly about ${subject}?",
    "options": ["Choice A", "Choice B", "Choice C", "Choice D"],
    "correctAnswer": "Choice A",
    "correctIndex": 0,
    "explanation": "Concise technical explanation of why Choice A is correct.",
    "difficulty": ${difficulty},
    "xpReward": ${difficulty * 20}
  }
]
${exclusionBlock}
`;

  const candidateModels = getCandidateModels();
  const errors = [];

  for (const modelName of candidateModels) {
    try {
      const responseText = await callModelWithTimeout(genAI, modelName, prompt, MODEL_TIMEOUT_MS);
      const questions = parseAndSanitizeQuestions(responseText, difficulty, existingQuestions);
      if (questions.length > 0) {
        return questions.slice(0, count);
      }
      throw new Error(`Model ${modelName} returned 0 unique valid questions`);
    } catch (err) {
      const reason = err.name === 'AbortError' ? `timed out after ${MODEL_TIMEOUT_MS}ms` : err.message;
      errors.push(`${modelName}: ${reason}`);
    }
  }

  throw new Error(`Gemini subject replenishment failed (${errors.join(' | ')})`);
}

module.exports = {
  generateQuestionsFromText,
  generateSubjectQuestions,
  parseAndSanitizeQuestions,
  shuffleOptions,
  validateQuestion,
  getCandidateModels,
};
