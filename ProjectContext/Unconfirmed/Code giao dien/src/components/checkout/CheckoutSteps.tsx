import React from 'react';
import { CheckIcon } from 'lucide-react';

const steps = ['Giỏ hàng', 'Giao hàng & Thanh toán', 'Hoàn tất'];

export function CheckoutSteps({ current }: {current: number;}) {
  return (
    <ol className="flex items-center gap-2 rounded-md border border-gray-300 bg-white px-5 py-3" aria-label="Các bước đặt hàng">
      {steps.map((label, i) => {
        const done = i < current;
        const active = i === current;
        return (
          <li key={label} className="flex flex-1 items-center gap-2 last:flex-none">
            <span
              className={`flex h-6 w-6 shrink-0 items-center justify-center rounded-full border font-mono text-[11px] ${
              done || active ? 'border-gray-900 bg-gray-900 text-white' : 'border-gray-300 text-gray-400'}`
              }
              aria-current={active ? 'step' : undefined}>
              
              {done ? <CheckIcon size={12} /> : i + 1}
            </span>
            <span className={`whitespace-nowrap text-sm ${active ? 'font-semibold' : 'text-gray-500'}`}>{label}</span>
            {i < steps.length - 1 && <span className="mx-2 h-px flex-1 border-t border-dashed border-gray-300" />}
          </li>);

      })}
    </ol>);

}