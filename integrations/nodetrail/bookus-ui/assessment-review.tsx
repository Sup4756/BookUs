"use client";

import type { GraphReview, ReviewedConcept } from "@/lib/decode";
import { vi as t } from "@/messages/vi";
import { SourceLink } from "./source-link";

export function AssessmentReview({ assessment, concepts }: {
  assessment: GraphReview["assessment"];
  concepts: ReviewedConcept[];
}) {
  if (!assessment || !assessment.answered) return null;
  const entries = [...assessment.concepts].sort((a, b) => b.incorrect - a.incorrect);
  return (
    <section className="panel bookus-assessment" aria-labelledby="assessment-heading">
      <h2 id="assessment-heading">Kết quả luyện tập</h2>
      <dl className="bookus-review-summary">
        <div><dt>{t.live.answered}</dt><dd>{assessment.answered}</dd></div>
        <div><dt>{t.live.correctCount}</dt><dd>{assessment.correct}</dd></div>
        <div><dt>{t.live.incorrectCount}</dt><dd>{assessment.incorrect}</dd></div>
      </dl>
      {entries.filter((entry) => entry.correct + entry.incorrect > 0).map((entry) => {
        const concept = concepts.find((value) => value.slug === entry.slug);
        return (
          <details key={entry.slug} className="bookus-review-detail">
            <summary>
              <strong>{concept?.name_vi || "Khái niệm trong tài liệu"}</strong>
              <span>{entry.correct} đúng · {entry.incorrect} sai</span>
            </summary>
            <div className="bookus-review-body">
              <p><strong>{t.live[entry.priority]}</strong>{entry.important && ` · ${t.live.important}`}</p>
              {entry.mistakes.map((mistake, index) => (
                <div className="bookus-review-mistake" key={index}>
                  <p><strong>{mistake.question}</strong></p>
                  <p>{t.live.chosenAnswer}: {mistake.chosen_answer}</p>
                  {mistake.misconception_vi && <p>{mistake.misconception_vi}</p>}
                </div>
              ))}
              {concept?.description_vi && <p>{concept.description_vi}</p>}
              {concept?.sources.map((url) => <SourceLink key={url} url={url} title="Đọc lại tài liệu" />)}
            </div>
          </details>
        );
      })}
    </section>
  );
}
