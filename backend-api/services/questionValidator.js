function normalizeOptionText(value) {
  if (typeof value !== 'string') return '';
  return value.trim().replace(/\s+/g, ' ');
}

function escapeRegExp(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function findExplanationAnswerMismatch(options, correctIndex, explanation) {
  if (!Array.isArray(options) || correctIndex < 0 || correctIndex >= options.length) {
    return { hasMismatch: false, suggestedIndex: null, reason: '' };
  }

  const normalizedExplanation = normalizeOptionText(explanation);
  if (!normalizedExplanation) {
    return { hasMismatch: false, suggestedIndex: null, reason: '' };
  }

  const explanationLower = normalizedExplanation.toLowerCase();
  const markedLower = normalizeOptionText(options[correctIndex]).toLowerCase();
  if (markedLower.length < 2) {
    return { hasMismatch: false, suggestedIndex: null, reason: '' };
  }

  if (explanationLower.includes(markedLower)) {
    return { hasMismatch: false, suggestedIndex: null, reason: '' };
  }

  const quotedMatches = [];
  for (let idx = 0; idx < options.length; idx++) {
    if (idx === correctIndex) continue;
    const optLower = normalizeOptionText(options[idx]).toLowerCase();
    if (optLower.length < 2) continue;

    const escaped = escapeRegExp(optLower);
    const quotedRegex = new RegExp(`(['"\`])${escaped}\\1`, 'i');
    if (quotedRegex.test(normalizedExplanation)) {
      quotedMatches.push({ idx, text: normalizeOptionText(options[idx]) });
    }
  }

  if (quotedMatches.length === 1) {
    const match = quotedMatches[0];
    return {
      hasMismatch: true,
      suggestedIndex: match.idx,
      reason: `Explanation quotes "${match.text}" rather than marked option "${normalizeOptionText(options[correctIndex])}"`,
    };
  }

  return { hasMismatch: false, suggestedIndex: null, reason: '' };
}

function resolveAndValidateQuestion(rawItem) {
  if (!rawItem || typeof rawItem !== 'object') {
    return { valid: false, reason: 'Question payload is not an object' };
  }

  const questionText = normalizeOptionText(rawItem.questionText);
  if (questionText.length < 10) {
    return { valid: false, reason: 'Question text is missing or too short' };
  }

  if (!Array.isArray(rawItem.options) || rawItem.options.length !== 4) {
    return { valid: false, reason: 'Question must contain exactly 4 options' };
  }

  const options = rawItem.options.map((opt) => normalizeOptionText(opt));
  if (options.some((opt) => opt.length === 0)) {
    return { valid: false, reason: 'One or more options are empty' };
  }

  const seenOptions = new Set();
  for (const opt of options) {
    const lower = opt.toLowerCase();
    if (seenOptions.has(lower)) {
      return { valid: false, reason: `Duplicate option detected: "${opt}"` };
    }
    seenOptions.add(lower);
  }

  let resolvedIndex = -1;
  const rawCorrectAnswer = typeof rawItem.correctAnswer === 'string'
    ? normalizeOptionText(rawItem.correctAnswer)
    : '';

  if (rawCorrectAnswer.length > 0) {
    const targetLower = rawCorrectAnswer.toLowerCase();
    const matchedIndex = options.findIndex((opt) => opt.toLowerCase() === targetLower);
    if (matchedIndex === -1) {
      return {
        valid: false,
        reason: `correctAnswer "${rawCorrectAnswer}" does not match any option`,
      };
    }
    resolvedIndex = matchedIndex;
  } else {
    if (
      typeof rawItem.correctIndex !== 'number' ||
      !Number.isInteger(rawItem.correctIndex) ||
      rawItem.correctIndex < 0 ||
      rawItem.correctIndex > 3
    ) {
      return { valid: false, reason: 'correctIndex must be an integer from 0 to 3' };
    }
    resolvedIndex = rawItem.correctIndex;
  }

  const explanation = typeof rawItem.explanation === 'string' ? rawItem.explanation.trim() : '';
  const mismatch = findExplanationAnswerMismatch(options, resolvedIndex, explanation);
  if (mismatch.hasMismatch) {
    return { valid: false, reason: mismatch.reason };
  }

  return {
    valid: true,
    questionText,
    options,
    correctIndex: resolvedIndex,
    explanation,
  };
}

module.exports = {
  normalizeOptionText,
  findExplanationAnswerMismatch,
  resolveAndValidateQuestion,
};
