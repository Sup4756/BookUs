import { useMemo, useState } from 'react';
import { categories, authors } from '../data/catalog';
import type { Book } from '../types/book';

export type SortKey = 'popular' | 'newest' | 'priceAsc' | 'priceDesc' | 'rating';

export type BookFilterState = {
  categoryIds: number[];
  authorIds: number[];
  publisherIds: number[];
  minPrice: string;
  maxPrice: string;
  minRating: string;
  inStockOnly: boolean;
  sort: SortKey;
};

function descendantIds(id: number): number[] {
  const children = categories.filter((c) => c.parentCategoryId === id);
  return [id, ...children.flatMap((c) => descendantIds(c.id))];
}

export function useBookFilters(books: Book[], query: string, initialCategory: number | null) {
  const [filters, setFilters] = useState<BookFilterState>({
    categoryIds: initialCategory ? [initialCategory] : [],
    authorIds: [],
    publisherIds: [],
    minPrice: '',
    maxPrice: '',
    minRating: '0',
    inStockOnly: false,
    sort: 'popular'
  });

  const results = useMemo(() => {
    const q = query.trim().toLowerCase();
    const expandedCats = filters.categoryIds.flatMap(descendantIds);
    const min = Number(filters.minPrice) || 0;
    const max = Number(filters.maxPrice) || Infinity;
    const list = books.filter((b) => {
      if (b.isDeleted) return false;
      if (q) {
        const authorText = b.authorIds.
        map((id) => authors.find((a) => a.id === id)?.fullName ?? '').
        join(' ').
        toLowerCase();
        if (!b.title.toLowerCase().includes(q) && !b.isbn.includes(q) && !authorText.includes(q)) return false;
      }
      if (expandedCats.length && !b.categoryIds.some((c) => expandedCats.includes(c))) return false;
      if (filters.authorIds.length && !b.authorIds.some((a) => filters.authorIds.includes(a))) return false;
      if (filters.publisherIds.length && !filters.publisherIds.includes(b.publisherId)) return false;
      if (b.salePrice < min || b.salePrice > max) return false;
      if (b.averageRating < Number(filters.minRating)) return false;
      if (filters.inStockOnly && b.stockQuantity === 0) return false;
      return true;
    });
    const sorted = [...list];
    switch (filters.sort) {
      case 'newest':
        sorted.sort((a, b) => b.publishYear - a.publishYear);
        break;
      case 'priceAsc':
        sorted.sort((a, b) => a.salePrice - b.salePrice);
        break;
      case 'priceDesc':
        sorted.sort((a, b) => b.salePrice - a.salePrice);
        break;
      case 'rating':
        sorted.sort((a, b) => b.averageRating - a.averageRating);
        break;
      default:
        sorted.sort((a, b) => b.reviewCount - a.reviewCount);
    }
    return sorted;
  }, [books, query, filters]);

  const toggleIn = (key: 'categoryIds' | 'authorIds' | 'publisherIds', id: number) =>
  setFilters((f) => ({
    ...f,
    [key]: f[key].includes(id) ? f[key].filter((x) => x !== id) : [...f[key], id]
  }));

  const reset = () =>
  setFilters((f) => ({
    ...f,
    categoryIds: [],
    authorIds: [],
    publisherIds: [],
    minPrice: '',
    maxPrice: '',
    minRating: '0',
    inStockOnly: false
  }));

  return { filters, setFilters, results, toggleIn, reset };
}