import React from 'react';

type ImageBoxProps = {
  label?: string;
  className?: string;
};

/** Khung ảnh giữ chỗ kiểu wireframe (dấu X) */
export function ImageBox({ label = 'Ảnh bìa', className = '' }: ImageBoxProps) {
  return (
    <div
      className={`relative overflow-hidden rounded border border-gray-300 bg-gray-100 ${className}`}
      role="img"
      aria-label={label}>
      
      <svg className="absolute inset-0 h-full w-full text-gray-300" preserveAspectRatio="none" aria-hidden="true">
        <line x1="0" y1="0" x2="100%" y2="100%" stroke="currentColor" strokeWidth="1" />
        <line x1="100%" y1="0" x2="0" y2="100%" stroke="currentColor" strokeWidth="1" />
      </svg>
      <span className="absolute inset-x-0 bottom-2 text-center font-mono text-[10px] uppercase tracking-wider text-gray-400">
        {label}
      </span>
    </div>);

}