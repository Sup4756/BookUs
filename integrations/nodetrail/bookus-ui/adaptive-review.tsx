"use client";

import { ArrowRight } from "lucide-react";
import type { KnowledgeGraph } from "@/lib/contracts";
import { Button } from "./ui/button";

export function AdaptiveReview({ graph, disabled, onStart }: {
  graph: KnowledgeGraph;
  disabled: boolean;
  onStart: () => void;
}) {
  const nodes = [...graph.nodes].sort((a, b) => a.p_known - b.p_known);
  const lookup = new Map(nodes.map((node) => [node.slug, node]));
  function weakFoundation(slug: string) {
    const seen = new Set([slug]);
    const queue = [slug];
    for (const target of queue) {
      for (const edge of graph.edges) {
        if (edge.to === target && !seen.has(edge.from)) {
          seen.add(edge.from);
          queue.push(edge.from);
        }
      }
    }
    return queue.slice(1).map((id) => lookup.get(id))
      .filter((node): node is KnowledgeGraph["nodes"][number] => node !== undefined && node.p_known < 0.5)
      .sort((a, b) => a.p_known - b.p_known)[0];
  }
  return (
    <section className="panel bookus-review-plan" aria-labelledby="review-plan-heading">
      <header className="bookus-section-head">
        <div>
          <h2 id="review-plan-heading">Kiến thức cần ôn</h2>
          <p>{nodes.length ? "Sắp theo mức hiểu ước tính, từ thấp đến cao." : "Tạo và xác nhận bản đồ kiến thức để bắt đầu."}</p>
        </div>
        {nodes.length > 0 && <Button disabled={disabled} onClick={onStart}>Bắt đầu ôn tập <ArrowRight size={16} /></Button>}
      </header>
      {nodes.length > 0 && <ul className="bookus-review-list">
        {nodes.map((node) => {
          const foundation = weakFoundation(node.slug);
          const score = Math.round(node.p_known * 100);
          const name = node.name_vi || "Khái niệm trong tài liệu";
          const priority = foundation || node.p_known < 0.5 ? "Cần củng cố" : node.p_known < 0.95 ? "Luyện thêm" : "Ôn duy trì";
          return (
            <li key={node.slug}>
              <div className="bookus-review-name">
                <h3>{name}</h3>
                {foundation?.name_vi && <p>Ôn trước: {foundation.name_vi}</p>}
              </div>
              <span className="bookus-review-priority">{priority}</span>
              <div className="bookus-review-meter">
                <progress value={node.p_known} max={1} aria-label={`Mức hiểu ${name}`} />
                <strong>{score}%</strong>
              </div>
            </li>
          );
        })}
      </ul>}
    </section>
  );
}
