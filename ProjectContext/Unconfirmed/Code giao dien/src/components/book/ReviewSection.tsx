import React, { useState } from 'react';
import { CheckCircle2Icon } from 'lucide-react';
import { Button } from '../Button';
import { RatingStars } from '../RatingStars';
import { Note } from '../wireframe/Note';
import { ReviewItem } from './ReviewItem';
import { useStore } from '../../contexts/StoreContext';
import { reviews as allReviews } from '../../data/reviews';
import type { Book, BookReview } from '../../types/book';

/** Sách mà người dùng hiện tại đã có đơn hàng Completed (giả lập) */
const purchasedBookIds = [1, 3, 7];

export function ReviewSection({ book }: {book: Book;}) {
  const { saveBook } = useStore();
  const [reviews, setReviews] = useState<BookReview[]>(allReviews.filter((r) => r.bookId === book.id));
  const [rating, setRating] = useState(0);
  const [content, setContent] = useState('');
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [success, setSuccess] = useState(false);
  const alreadyReviewed = reviews.some((r) => r.userName === 'Thái');

  const distribution = [5, 4, 3, 2, 1].map((star) => {
    const pct = star === 5 ? 62 : star === 4 ? 24 : star === 3 ? 9 : star === 2 ? 3 : 2;
    return { star, pct };
  });

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    if (rating < 1 || rating > 5) return setError('Vui lòng chọn số sao từ 1 đến 5.');
    if (content.trim().length < 10) return setError('Nội dung đánh giá tối thiểu 10 ký tự.');
    setError('');
    setSubmitting(true);
    setTimeout(() => {
      const newReview: BookReview = {
        id: Date.now(),
        bookId: book.id,
        userName: 'Thái',
        rating,
        content: content.trim(),
        isVerifiedPurchase: purchasedBookIds.includes(book.id),
        likes: 0,
        createdAt: '02/10/2026',
        comments: []
      };
      const newCount = book.reviewCount + 1;
      const newAvg = Math.round((book.averageRating * book.reviewCount + rating) / newCount * 10) / 10;
      saveBook({ ...book, averageRating: newAvg, reviewCount: newCount });
      setReviews((prev) => [newReview, ...prev]);
      setSubmitting(false);
      setSuccess(true);
      setRating(0);
      setContent('');
    }, 600);
  };

  return (
    <div className="grid gap-8 lg:grid-cols-[280px_1fr]">
      <div>
        <div className="rounded-md border border-gray-300 p-4 text-center">
          <p className="text-5xl font-extrabold">{book.averageRating.toFixed(1)}</p>
          <div className="mt-2 flex justify-center">
            <RatingStars value={book.averageRating} size={16} />
          </div>
          <p className="mt-1 font-mono text-xs text-gray-500">{book.reviewCount} đánh giá</p>
          <div className="mt-4 space-y-1.5">
            {distribution.map((d) =>
            <div key={d.star} className="flex items-center gap-2 font-mono text-[11px] text-gray-500">
                <span className="w-6">{d.star}★</span>
                <div className="h-1.5 flex-1 rounded-full bg-gray-200">
                  <div className="h-1.5 rounded-full bg-gray-700" style={{ width: `${d.pct}%` }} />
                </div>
                <span className="w-8 text-right">{d.pct}%</span>
              </div>
            )}
          </div>
        </div>
        <Note className="mt-3">
          Sau khi lưu Review → hệ thống tính lại AverageRating & ReviewCount và cập nhật vào bảng Books.
        </Note>
      </div>

      <div>
        {alreadyReviewed ?
        <div className="flex items-center gap-2 rounded-md border border-gray-300 bg-gray-50 px-4 py-3 text-sm">
            <CheckCircle2Icon size={16} className="text-gray-600" />
            {success ? 'Đăng review thành công! Điểm đánh giá đã được cập nhật.' : 'Bạn đã đánh giá sách này.'}
          </div> :

        <form onSubmit={submit} className="rounded-md border border-gray-300 p-4" noValidate>
            <h3 className="font-semibold">Viết đánh giá của bạn</h3>
            <div className="mt-3 flex items-center gap-3">
              <span className="font-mono text-xs text-gray-500">Chấm điểm:</span>
              <RatingStars value={rating} size={20} onChange={setRating} />
            </div>
            <label htmlFor="review-content" className="mt-3 block font-mono text-xs text-gray-500">
              Nội dung cảm nhận
            </label>
            <textarea
            id="review-content"
            value={content}
            onChange={(e) => setContent(e.target.value)}
            rows={3}
            placeholder="Chia sẻ cảm nhận của bạn về cuốn sách..."
            className="mt-1 w-full rounded border border-gray-300 px-3 py-2 text-sm focus:border-gray-500 focus:outline-none" />
          
            {error &&
          <p className="mt-1 text-xs text-red-600" role="alert">
                {error}
              </p>
          }
            <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
              <p className="font-mono text-[11px] text-gray-500">
                {purchasedBookIds.includes(book.id) ?
              '✓ Bạn đã mua sách này — review sẽ có nhãn “Đã mua sách”.' :
              'Bạn chưa mua sách này — review không có nhãn “Đã mua sách”.'}
              </p>
              <Button type="submit" size="small" loading={submitting}>
                Đăng review
              </Button>
            </div>
          </form>
        }
        <div className="mt-3 grid gap-2 md:grid-cols-2">
          <Note>Rating chỉ từ 1–5. Cặp (BookId, UserId) là Unique → mỗi người chỉ 1 review/sách.</Note>
          <Note>IsVerifiedPurchase = True nếu người dùng có đơn hàng chứa sách ở trạng thái Completed.</Note>
        </div>

        <div className="mt-4">
          {reviews.length === 0 ?
          <p className="py-10 text-center font-mono text-xs text-gray-500">Chưa có đánh giá nào. Hãy là người đầu tiên!</p> :

          reviews.map((r) => <ReviewItem key={r.id} review={r} />)
          }
        </div>
      </div>
    </div>);

}