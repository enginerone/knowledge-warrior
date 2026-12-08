function normalizeText(value) {
  if (typeof value !== 'string') return '';
  return value.trim().replace(/\s+/g, ' ');
}

function escapeRegExp(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

export function detectAnswerMismatch(question) {
  const options = question?.choices || question?.options || [];
  const correctIndex = question?.correctIndex;
  const explanation = normalizeText(question?.explanation || '');

  if (!Array.isArray(options) || correctIndex < 0 || correctIndex >= options.length || !explanation) {
    return { hasMismatch: false, suggestedIndex: null };
  }

  const explanationLower = explanation.toLowerCase();
  const markedLower = normalizeText(options[correctIndex]).toLowerCase();
  if (markedLower.length < 2 || explanationLower.includes(markedLower)) {
    return { hasMismatch: false, suggestedIndex: null };
  }

  const quotedMatches = [];
  for (let idx = 0; idx < options.length; idx++) {
    if (idx === correctIndex) continue;
    const optLower = normalizeText(options[idx]).toLowerCase();
    if (optLower.length < 2) continue;

    const escaped = escapeRegExp(optLower);
    const quotedRegex = new RegExp(`(['"\`])${escaped}\\1`, 'i');
    if (quotedRegex.test(explanation)) {
      quotedMatches.push(idx);
    }
  }

  if (quotedMatches.length === 1) {
    return { hasMismatch: true, suggestedIndex: quotedMatches[0] };
  }

  return { hasMismatch: false, suggestedIndex: null };
}
