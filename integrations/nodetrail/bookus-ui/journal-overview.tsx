"use client";

import { ArrowRight, Plus } from "lucide-react";
import type { KnowledgeGraph } from "@/lib/contracts";
import { KnowledgeMap } from "./knowledge-map";
import { Sena } from "./sena";
import { Button } from "./ui/button";
import { ErrorState, Loading } from "./async-state";

type Destination = "map" | "learn" | "reviews";
interface Props {
  graph: KnowledgeGraph;
  selected: string;
  subject: string;
  approved: boolean;
  loading?: boolean;
  error?: unknown;
  onSelect: (slug: string) => void;
  onRetry: () => void;
  onNavigate: (destination: Destination) => void;
  onNewTopic: () => void;
}

export function JournalOverview({ graph, selected, subject, approved, loading,
  error, onSelect, onRetry, onNavigate, onNewTopic }: Props) {
  const current = graph.nodes.find((node) => node.slug === selected);
  return (
    <div className="bookus-overview">
      <header className="bookus-welcome">
        <div>
          <h1>Học cùng AI</h1>
          <p>Tải PDF để tạo sơ đồ kiến thức, luyện trắc nghiệm và ôn lại phần chưa vững.</p>
          <Button onClick={onNewTopic}><Plus size={17} /> Tạo lộ trình học</Button>
        </div>
        <Sena size={190} eager />
      </header>
      <section className="panel bookus-map-preview" aria-label="Bản đồ kiến thức">
        <header className="bookus-section-head">
          <div>
            <h2>{subject}</h2>
            {graph.nodes.length > 0 && <p>{graph.nodes.filter((node) => node.mastered).length}/{graph.nodes.length} khái niệm đã nắm vững</p>}
          </div>
          {current && <Button variant="secondary" onClick={() => onNavigate(approved ? "learn" : "map")}>
            {approved ? "Tiếp tục học" : "Xem và xác nhận bản đồ"}<ArrowRight size={16} />
          </Button>}
        </header>
        {loading ? <Loading /> : error ? <ErrorState error={error} onRetry={onRetry} /> : graph.nodes.length > 0 ? (
          <div className="atlas-canvas">
            <KnowledgeMap graph={graph} selected={selected} onSelect={onSelect} variant="atlas" />
          </div>
        ) : <p className="bookus-empty">Sơ đồ kiến thức sẽ hiện ở đây khi PDF được xử lý xong.</p>}
      </section>
    </div>
  );
}
