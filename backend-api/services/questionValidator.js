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

function isTrueFalseType(rawItem) {
  if (!rawItem || typeof rawItem !== 'object') return false;
  return typeof rawItem.questionType === 'string' &&
    rawItem.questionType.trim().toLowerCase() === 'true_false';
}

function normalizeTrueFalseQuestion(rawOptions, rawCorrectIndex) {
  const options = Array.isArray(rawOptions)
    ? rawOptions.map((opt) => normalizeOptionText(opt))
    : [];

  let isTrueCorrect = true;
  if (Number.isInteger(rawCorrectIndex) && rawCorrectIndex >= 0 && rawCorrectIndex < options.length) {
    const selected = options[rawCorrectIndex].toLowerCase();
    if (/^false\b/.test(selected)) {
      isTrueCorrect = false;
    } else if (/^true\b/.test(selected)) {
      isTrueCorrect = true;
    } else {
      isTrueCorrect = rawCorrectIndex === 0;
    }
  } else if (rawCorrectIndex === 1) {
    isTrueCorrect = false;
  }

  return {
    options: ['True', 'False'],
    correctIndex: isTrueCorrect ? 0 : 1,
  };
}

function resolveAndValidateQuestion(rawItem) {
  if (!rawItem || typeof rawItem !== 'object') {
    return { valid: false, reason: 'Question payload is not an object' };
  }

  const questionText = normalizeOptionText(rawItem.questionText);
  if (questionText.length < 10) {
    return { valid: false, reason: 'Question text is missing or too short' };
  }

  const trueFalseMode = isTrueFalseType(rawItem);
  if (trueFalseMode) {
    if (!Array.isArray(rawItem.options) || (rawItem.options.length !== 2 && rawItem.options.length !== 4)) {
      return { valid: false, reason: 'True or False questions must contain 2 options (True and False)' };
    }

    const rawOptions = rawItem.options.map((opt) => normalizeOptionText(opt));
    if (rawOptions.some((opt) => opt.length === 0)) {
      return { valid: false, reason: 'One or more True or False options are empty' };
    }

    let rawResolvedIndex = -1;
    const rawCorrectAnswer = typeof rawItem.correctAnswer === 'string'
      ? normalizeOptionText(rawItem.correctAnswer)
      : '';

    if (rawCorrectAnswer.length > 0) {
      const targetLower = rawCorrectAnswer.toLowerCase();
      if (/^true\b/.test(targetLower)) {
        rawResolvedIndex = 0;
        const normalized = { options: ['True', 'False'], correctIndex: 0 };
        const explanation = typeof rawItem.explanation === 'string' ? rawItem.explanation.trim() : '';
        return {
          valid: true,
          questionText,
          options: normalized.options,
          correctIndex: normalized.correctIndex,
          explanation,
        };
      }
      if (/^false\b/.test(targetLower)) {
        const normalized = { options: ['True', 'False'], correctIndex: 1 };
        const explanation = typeof rawItem.explanation === 'string' ? rawItem.explanation.trim() : '';
        return {
          valid: true,
          questionText,
          options: normalized.options,
          correctIndex: normalized.correctIndex,
          explanation,
        };
      }
      const matchedIndex = rawOptions.findIndex((opt) => opt.toLowerCase() === targetLower);
      if (matchedIndex === -1) {
        return {
          valid: false,
          reason: `correctAnswer "${rawCorrectAnswer}" does not match True or False`,
        };
      }
      rawResolvedIndex = matchedIndex;
    } else {
      if (
        typeof rawItem.correctIndex !== 'number' ||
        !Number.isInteger(rawItem.correctIndex) ||
        rawItem.correctIndex < 0 ||
        rawItem.correctIndex >= rawOptions.length
      ) {
        return { valid: false, reason: 'correctIndex must be 0 (True) or 1 (False)' };
      }
      rawResolvedIndex = rawItem.correctIndex;
    }

    const normalized = normalizeTrueFalseQuestion(rawOptions, rawResolvedIndex);
    const explanation = typeof rawItem.explanation === 'string' ? rawItem.explanation.trim() : '';
    return {
      valid: true,
      questionText,
      options: normalized.options,
      correctIndex: normalized.correctIndex,
      explanation,
    };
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
  normalizeTrueFalseQuestion,
  findExplanationAnswerMismatch,
  resolveAndValidateQuestion,
};
