import type { BookReview } from '../types/book';

export const reviews: BookReview[] = [
{
  id: 1,
  bookId: 1,
  userName: 'Minh Anh',
  rating: 5,
  content:
  'Đọc xong thấy nhớ tuổi thơ kinh khủng. Văn phong nhẹ nhàng, nhiều đoạn rất thấm.',
  isVerifiedPurchase: true,
  likes: 24,
  createdAt: '12/09/2026',
  comments: [
  { id: 1, userName: 'Hoàng Long', content: 'Đồng ý, chương cuối hay nhất!', parentCommentId: null, likes: 3 },
  { id: 2, userName: 'Minh Anh', content: 'Chuẩn luôn bạn ơi 😄', parentCommentId: 1, likes: 1 }]

},
{
  id: 2,
  bookId: 1,
  userName: 'Thu Trang',
  rating: 4,
  content: 'Sách hay nhưng hơi ngắn. Bìa đẹp, giao hàng nhanh.',
  isVerifiedPurchase: false,
  likes: 8,
  createdAt: '02/09/2026',
  comments: []
}];