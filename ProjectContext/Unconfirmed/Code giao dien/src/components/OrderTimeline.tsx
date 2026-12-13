import React from 'react';
import { CheckIcon, XIcon } from 'lucide-react';
import { orderStatusFlow, orderStatusLabel } from '../utils/format';
import type { OrderStatus } from '../types/order';

export function OrderTimeline({ status }: {status: OrderStatus;}) {
  if (status === 'Cancelled') {
    return (
      <div className="flex items-center gap-2 rounded border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
        <XIcon size={14} /> Đơn hàng đã bị hủy
      </div>);

  }
  const currentIndex = orderStatusFlow.indexOf(status);
  return (
    <ol className="flex items-start" aria-label="Tiến trình đơn hàng">
      {orderStatusFlow.map((s, i) => {
        const reached = i <= currentIndex;
        return (
          <li key={s} className="flex flex-1 flex-col items-center text-center last:flex-none">
            <div className="flex w-full items-center">
              <span
                className={`mx-auto flex h-7 w-7 shrink-0 items-center justify-center rounded-full border ${
                reached ? 'border-gray-900 bg-gray-900 text-white' : 'border-gray-300 bg-white text-gray-400'}`
                }
                aria-current={i === currentIndex ? 'step' : undefined}>
                
                {reached ? <CheckIcon size={13} /> : <span className="font-mono text-[11px]">{i + 1}</span>}
              </span>
              {i < orderStatusFlow.length - 1 &&
              <span className={`h-px flex-1 ${i < currentIndex ? 'bg-gray-900' : 'border-t border-dashed border-gray-300'}`} />
              }
            </div>
            <span className={`mt-1.5 pr-4 text-[11px] ${reached ? 'font-semibold' : 'text-gray-400'}`}>
              {orderStatusLabel[s]}
            </span>
          </li>);

      })}
    </ol>);

}