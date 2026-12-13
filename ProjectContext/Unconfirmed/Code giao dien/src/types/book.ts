export type Category = {
  id: number;
  name: string;
  parentCategoryId: number | null;
};

export type Author = {
  id: number;
  fullName: string;
};

export type Publisher = {
  id: number;
  name: string;
};

export type Book = {
  id: number;
  title: string;
  isbn: string;
  sku: string;
  originalPrice: number;
  salePrice: number;
  stockQuantity: number;
  averageRating: number;
  reviewCount: number;
  isDeleted: boolean;
  publisherId: number;
  authorIds: number[];
  categoryIds: number[];
  pages: number;
  publishYear: number;
  description: string;
};

export type ReviewComment = {
  id: number;
  userName: string;
  content: string;
  parentCommentId: number | null;
  likes: number;
};

export type BookReview = {
  id: number;
  bookId: number;
  userName: string;
  rating: number;
  content: string;
  isVerifiedPurchase: boolean;
  likes: number;
  createdAt: string;
  comments: ReviewComment[];
};

export type TrackingStatus = 'None' | 'WantToRead' | 'CurrentlyReading' | 'Read';