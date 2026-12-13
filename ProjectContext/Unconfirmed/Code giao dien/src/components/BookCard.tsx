import React from 'react';
import { Link } from 'react-router-dom';
import { ShoppingCartIcon } from 'lucide-react';
import { Button } from './Button';
import { ImageBox } from './wireframe/ImageBox';
import { RatingStars } from './RatingStars';
import { useStore } from '../contexts/StoreContext';
import { authors } from '../data/catalog';
import { discountPercent, formatVnd } from '../utils/format';
import type { Book } from '../types/book';

export function BookCard({ book }: {book: Book;}) {
  const { addToCart } = useStore();
  const outOfStock = book.stockQuantity === 0;
  const percent = discountPercent(book.originalPrice, book.salePrice);
  const authorNames = book.authorIds.
  map((id) => authors.find((a) => a.id === id)?.fullName).
  filter(Boolean).
  join(', ');

  return (
    <article className="group flex flex-col rounded-md border border-gray-300 bg-white p-3">
      <Link to={`/books/${book.id}`} className="relative block focus:outline-none focus-visible:ring-2 focus-visible:ring-gray-400">
        <ImageBox className="aspect-[3/4] w-full" />
        {percent > 0 &&
        <span className="absolute left-2 top-2 rounded-sm bg-gray-800 px-1.5 py-0.5 font-mono text-[10px] text-white">
            -{percent}%
          </span>
        }
        {outOfStock &&
        <span className="absolute inset-0 flex items-center justify-center bg-white/70 font-mono text-xs font-medium uppercase tracking-wider text-gray-600">
            Hết hàng
          </span>
        }
      </Link>
      <div className="mt-3 flex flex-1 flex-col">
        <Link to={`/books/${book.id}`} className="line-clamp-2 text-sm font-semibold leading-snug text-gray-900 hover:underline">
          {book.title}
        </Link>
        <p className="mt-1 truncate font-mono text-[11px] text-gray-500">{authorNames}</p>
        <div className="mt-1.5 flex items-center gap-1.5">
          <RatingStars value={book.averageRating} size={12} />
          <span className="font-mono text-[11px] text-gray-500">({book.reviewCount})</span>
        </div>
        <div className="mt-2 flex items-baseline gap-2">
          <span className="text-base font-bold text-gray-900">{formatVnd(book.salePrice)}</span>
          {percent > 0 &&
          <span className="font-mono text-[11px] text-gray-400 line-through">{formatVnd(book.originalPrice)}</span>
          }
        </div>
        <div className="mt-3 pt-1">
          <Button
            variant={outOfStock ? 'secondary' : 'primary'}
            size="small"
            disabled={outOfStock}
            leftIcon={<ShoppingCartIcon size={14} />}
            onClick={() => addToCart(book.id, 1)}
            className="w-full">
            
            {outOfStock ? 'Tạm hết hàng' : 'Thêm vào giỏ'}
          </Button>
        </div>
      </div>
    </article>);

}