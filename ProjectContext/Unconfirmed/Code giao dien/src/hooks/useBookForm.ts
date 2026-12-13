import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useStore } from '../contexts/StoreContext';
import type { Book } from '../types/book';

export type BookFormValues = {
  title: string;
  isbn: string;
  sku: string;
  originalPrice: string;
  salePrice: string;
  stockQuantity: string;
  pages: string;
  publishYear: string;
  publisherId: string;
  authorIds: string[];
  categoryIds: string[];
  description: string;
};

export type BookFormErrors = Partial<Record<keyof BookFormValues, string>>;

function toValues(book?: Book): BookFormValues {
  return {
    title: book?.title ?? '',
    isbn: book?.isbn ?? '',
    sku: book?.sku ?? '',
    originalPrice: book ? String(book.originalPrice) : '',
    salePrice: book ? String(book.salePrice) : '',
    stockQuantity: book ? String(book.stockQuantity) : '0',
    pages: book ? String(book.pages) : '',
    publishYear: book ? String(book.publishYear) : '2026',
    publisherId: book ? String(book.publisherId) : '',
    authorIds: book?.authorIds.map(String) ?? [],
    categoryIds: book?.categoryIds.map(String) ?? [],
    description: book?.description ?? ''
  };
}

export function useBookForm(bookId: number | null) {
  const { books, saveBook } = useStore();
  const navigate = useNavigate();
  const existing = bookId ? books.find((b) => b.id === bookId) : undefined;
  const [values, setValues] = useState<BookFormValues>(toValues(existing));
  const [errors, setErrors] = useState<BookFormErrors>({});
  const [saving, setSaving] = useState(false);

  const set = <K extends keyof BookFormValues,>(key: K, value: BookFormValues[K]) =>
  setValues((v) => ({ ...v, [key]: value }));

  const validate = (): BookFormErrors => {
    const e: BookFormErrors = {};
    const others = books.filter((b) => b.id !== existing?.id);
    if (!values.title.trim()) e.title = 'Tên sách là bắt buộc.';
    if (!/^\d{13}$/.test(values.isbn)) e.isbn = 'ISBN gồm 13 chữ số.';else
    if (others.some((b) => b.isbn === values.isbn)) e.isbn = 'ISBN đã tồn tại (Unique).';
    if (!values.sku.trim()) e.sku = 'SKU là bắt buộc.';else
    if (others.some((b) => b.sku.toLowerCase() === values.sku.trim().toLowerCase())) e.sku = 'SKU đã tồn tại (Unique).';
    const op = Number(values.originalPrice);
    const sp = Number(values.salePrice);
    if (!(op > 0)) e.originalPrice = 'Giá gốc phải lớn hơn 0.';
    if (!(sp > 0)) e.salePrice = 'Giá bán phải lớn hơn 0.';else
    if (op > 0 && sp > op) e.salePrice = 'Giá bán phải ≤ giá gốc.';
    const stock = Number(values.stockQuantity);
    if (!Number.isInteger(stock) || stock < 0) e.stockQuantity = 'Tồn kho là số nguyên ≥ 0.';
    if (!values.publisherId) e.publisherId = 'Chọn nhà xuất bản.';
    if (values.authorIds.length === 0) e.authorIds = 'Chọn ít nhất 1 tác giả.';
    if (values.categoryIds.length === 0) e.categoryIds = 'Chọn ít nhất 1 danh mục.';
    return e;
  };

  const submit = () => {
    const e = validate();
    setErrors(e);
    if (Object.keys(e).length > 0) return;
    setSaving(true);
    setTimeout(() => {
      const book: Book = {
        id: existing?.id ?? Math.max(...books.map((b) => b.id)) + 1,
        title: values.title.trim(),
        isbn: values.isbn,
        sku: values.sku.trim().toUpperCase(),
        originalPrice: Number(values.originalPrice),
        salePrice: Number(values.salePrice),
        stockQuantity: Number(values.stockQuantity),
        averageRating: existing?.averageRating ?? 0,
        reviewCount: existing?.reviewCount ?? 0,
        isDeleted: existing?.isDeleted ?? false,
        publisherId: Number(values.publisherId),
        authorIds: values.authorIds.map(Number),
        categoryIds: values.categoryIds.map(Number),
        pages: Number(values.pages) || 0,
        publishYear: Number(values.publishYear) || 2026,
        description: values.description.trim()
      };
      saveBook(book);
      setSaving(false);
      navigate('/admin/books');
    }, 600);
  };

  return { existing, values, set, errors, saving, submit };
}