import React from 'react';
import { MinusIcon, PlusIcon } from 'lucide-react';

type QuantityStepperProps = {
  value: number;
  max: number;
  onChange: (value: number) => void;
  disabled?: boolean;
};

export function QuantityStepper({ value, max, onChange, disabled = false }: QuantityStepperProps) {
  return (
    <div className="inline-flex items-center rounded border border-gray-300 bg-white">
      <button
        type="button"
        className="flex h-9 w-9 items-center justify-center text-gray-600 hover:bg-gray-50 disabled:cursor-not-allowed disabled:text-gray-300"
        onClick={() => onChange(value - 1)}
        disabled={disabled || value <= 1}
        aria-label="Giảm số lượng">
        
        <MinusIcon size={14} />
      </button>
      <span className="w-10 text-center font-mono text-sm" aria-live="polite">
        {value}
      </span>
      <button
        type="button"
        className="flex h-9 w-9 items-center justify-center text-gray-600 hover:bg-gray-50 disabled:cursor-not-allowed disabled:text-gray-300"
        onClick={() => onChange(value + 1)}
        disabled={disabled || value >= max}
        aria-label="Tăng số lượng">
        
        <PlusIcon size={14} />
      </button>
    </div>);

}