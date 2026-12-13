import React, { useState } from 'react';
import { BadgeCheckIcon, FlagIcon, MessageCircleIcon, ThumbsUpIcon, UserIcon } from 'lucide-react';
import { Badge } from '../Badge';
import { RatingStars } from '../RatingStars';
import type { BookReview } from '../../types/book';

export function ReviewItem({ review }: {review: BookReview;}) {
  const [liked, setLiked] = useState(false);
  const [reported, setReported] = useState(false);
  const roots = review.comments.filter((c) => c.parentCommentId === null);

  return (
    <article className="border-b border-dashed border-gray-300 py-5 last:border-0">
      <header className="flex flex-wrap items-center gap-3">
        <span className="flex h-9 w-9 items-center justify-center rounded-full border border-gray-300 bg-gray-100">
          <UserIcon size={16} className="text-gray-500" />
        </span>
        <div>
          <p className="text-sm font-semibold">{review.userName}</p>
          <div className="flex items-center gap-2">
            <RatingStars value={review.rating} size={12} />
            <span className="font-mono text-[11px] text-gray-400">{review.createdAt}</span>
          </div>
        </div>
        {review.isVerifiedPurchase &&
        <Badge variant="success" style="bordered" size="small">
            <span className="flex items-center gap-1">
              <BadgeCheckIcon size={12} /> Đã mua sách
            </span>
          </Badge>
        }
      </header>
      <p className="mt-3 text-sm leading-relaxed text-gray-700">{review.content}</p>
      <div className="mt-3 flex items-center gap-4 font-mono text-xs text-gray-500">
        <button
          type="button"
          onClick={() => setLiked((v) => !v)}
          className={`flex items-center gap-1 hover:text-gray-900 ${liked ? 'text-gray-900' : ''}`}
          aria-pressed={liked}>
          
          <ThumbsUpIcon size={13} className={liked ? 'fill-gray-800' : ''} /> {review.likes + (liked ? 1 : 0)}
        </button>
        <span className="flex items-center gap-1">
          <MessageCircleIcon size={13} /> {review.comments.length} bình luận
        </span>
        <button
          type="button"
          onClick={() => setReported(true)}
          disabled={reported}
          className="ml-auto flex items-center gap-1 hover:text-gray-900 disabled:text-gray-400">
          
          <FlagIcon size={13} /> {reported ? 'Đã báo cáo' : 'Báo cáo'}
        </button>
      </div>

      {roots.length > 0 &&
      <div className="mt-3 space-y-2 border-l-2 border-gray-200 pl-4">
          {roots.map((c) =>
        <div key={c.id}>
              <p className="text-sm">
                <span className="font-semibold">{c.userName}</span>{' '}
                <span className="text-gray-700">{c.content}</span>
              </p>
              {review.comments.
          filter((r) => r.parentCommentId === c.id).
          map((r) =>
          <p key={r.id} className="ml-5 mt-1.5 border-l-2 border-gray-200 pl-3 text-sm">
                    <span className="font-semibold">{r.userName}</span>{' '}
                    <span className="text-gray-700">{r.content}</span>
                  </p>
          )}
            </div>
        )}
        </div>
      }
    </article>);

}