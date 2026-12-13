import React, { useEffect } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ChevronLeftIcon, ChevronRightIcon, SearchXIcon } from 'lucide-react';
import { BookCard } from '../components/BookCard';
import { BookFilters } from '../components/BookFilters';
import { Select } from '../components/Select';
import { Button } from '../components/Button';
import { Note } from '../components/wireframe/Note';
import { useStore } from '../contexts/StoreContext';
import { useBookFilters, type SortKey } from '../hooks/useBookFilters';

const sortOptions = [
{ value: 'popular', label: 'Phổ biến nhất' },
{ value: 'newest', label: 'Mới nhất' },
{ value: 'priceAsc', label: 'Giá tăng dần' },
{ value: 'priceDesc', label: 'Giá giảm dần' },
{ value: 'rating', label: 'Đánh giá cao' }];


export function BookList() {
  const { books } = useStore();
  const [params] = useSearchParams();
  const query = params.get('q') ?? '';
  const category = params.get('category');
  const { filters, setFilters, results, toggleIn, reset } = useBookFilters(
    books,
    query,
    category ? Number(category) : null
  );

  useEffect(() => {
    setFilters((f) => ({ ...f, categoryIds: category ? [Number(category)] : [] }));
  }, [category, setFilters]);

  return (
    <div>
      <nav className="mb-4 font-mono text-xs text-gray-500" aria-label="Breadcrumb">
        <Link to="/" className="hover:underline">Trang chủ</Link> / <span className="text-gray-800">Danh sách sách</span>
      </nav>

      <div className="grid gap-6 lg:grid-cols-[260px_1fr]">
        <BookFilters
          filters={filters}
          onToggle={toggleIn}
          onChange={(patch) => setFilters((f) => ({ ...f, ...patch }))}
          onReset={reset} />
        

        <section aria-labelledby="results-title">
          <div className="mb-4 flex flex-wrap items-end justify-between gap-4 rounded-md border border-gray-300 bg-white px-4 py-3">
            <div>
              <h1 id="results-title" className="text-xl font-bold">
                {query ? `Kết quả cho “${query}”` : 'Tất cả sách'}
              </h1>
              <p className="font-mono text-xs text-gray-500">{results.length} đầu sách</p>
            </div>
            <div className="w-52">
              <Select
                options={sortOptions}
                value={filters.sort}
                onChange={(v) => setFilters((f) => ({ ...f, sort: v as SortKey }))}
                placeholder="Sắp xếp" />
              
            </div>
          </div>

          <div className="mb-4 grid gap-2 md:grid-cols-2">
            <Note>Chỉ hiển thị sách có IsDeleted = 0 (xóa mềm sẽ ẩn khỏi cửa hàng).</Note>
            <Note>StockQuantity = 0 → hiện “Hết hàng” và khóa nút Mua/Thêm vào giỏ.</Note>
          </div>

          {results.length === 0 ?
          <div className="flex flex-col items-center justify-center rounded-md border border-dashed border-gray-400 bg-white py-20 text-center">
              <SearchXIcon size={32} className="text-gray-400" />
              <p className="mt-3 font-semibold">Không tìm thấy sách phù hợp</p>
              <p className="mt-1 font-mono text-xs text-gray-500">Thử bỏ bớt bộ lọc hoặc đổi từ khóa</p>
              <div className="mt-4">
                <Button variant="secondary" size="small" onClick={reset}>
                  Xóa tất cả bộ lọc
                </Button>
              </div>
            </div> :

          <div className="grid grid-cols-2 gap-4 md:grid-cols-3 xl:grid-cols-4">
              {results.map((b) =>
            <BookCard key={b.id} book={b} />
            )}
            </div>
          }

          {results.length > 0 &&
          <nav className="mt-8 flex items-center justify-center gap-1" aria-label="Phân trang">
              <Button variant="secondary" size="small" iconOnly={<ChevronLeftIcon size={14} />} aria-label="Trang trước" disabled />
              {[1, 2, 3].map((p) =>
            <button
              key={p}
              type="button"
              aria-current={p === 1 ? 'page' : undefined}
              className={`h-8 w-8 rounded font-mono text-xs ${
              p === 1 ? 'bg-gray-900 text-white' : 'border border-gray-300 bg-white text-gray-600 hover:bg-gray-50'}`
              }>
              
                  {p}
                </button>
            )}
              <Button variant="secondary" size="small" iconOnly={<ChevronRightIcon size={14} />} aria-label="Trang sau" />
            </nav>
          }
        </section>
      </div>
    </div>);

}