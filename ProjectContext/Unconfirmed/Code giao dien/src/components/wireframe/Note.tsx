import React from 'react';
import { useShowAnnotations } from '../../contexts/AnnotationContext';

type NoteProps = {
  children: React.ReactNode;
  label?: string;
  className?: string;
};

/** Ghi chú nghiệp vụ / ràng buộc CSDL hiển thị trên wireframe */
export function Note({ children, label = 'RÀNG BUỘC', className = '' }: NoteProps) {
  const show = useShowAnnotations();
  if (!show) return null;
  return (
    <div
      className={`flex items-start gap-2 rounded border border-dashed border-amber-400 bg-amber-50 px-2.5 py-1.5 font-mono text-[11px] leading-relaxed text-amber-900 ${className}`}
      role="note">
      
      <span className="shrink-0 rounded-sm bg-amber-400 px-1 py-px text-[10px] font-medium text-white">
        {label}
      </span>
      <span>{children}</span>
    </div>);

}