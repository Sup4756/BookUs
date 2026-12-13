import React from 'react';
import { StarIcon } from 'lucide-react';

type RatingStarsProps = {
  value: number;
  size?: number;
  onChange?: (value: number) => void;
};

export function RatingStars({ value, size = 14, onChange }: RatingStarsProps) {
  const rounded = Math.round(value);
  return (
    <div className="flex items-center gap-0.5" aria-label={`${value} trên 5 sao`}>
      {[1, 2, 3, 4, 5].map((n) => {
        const filled = n <= rounded;
        const icon =
        <StarIcon
          size={size}
          className={filled ? 'fill-gray-700 text-gray-700' : 'text-gray-300'}
          aria-hidden="true" />;


        return onChange ?
        <button
          key={n}
          type="button"
          onClick={() => onChange(n)}
          className="rounded p-0.5 hover:bg-gray-100 focus:outline-none focus-visible:ring-2 focus-visible:ring-gray-400"
          aria-label={`${n} sao`}>
          
            {icon}
          </button> :

        <span key={n}>{icon}</span>;

      })}
    </div>);

}