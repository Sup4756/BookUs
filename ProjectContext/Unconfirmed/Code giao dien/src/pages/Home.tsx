import React from 'react';
import { Link } from 'react-router-dom';
import { ArrowRightIcon, TruckIcon, ShieldCheckIcon, CreditCardIcon, AwardIcon } from 'lucide-react';
import { BookCard } from '../components/BookCard';
import { ImageBox } from '../components/wireframe/ImageBox';
import { Note } from '../components/wireframe/Note';
import { Button } from '../components/Button';
import { useStore } from '../contexts/StoreContext';
import { categories } from '../data/catalog';
import type { Book } from '../types/book';

function Shelf({ title, books, link }: {title: string;books: Book[];link: string;}) {
  return (
    <section className="mt-10" aria-label={title}>
      <div className="mb-4 flex items-end justify-between border-b border-gray-300 pb-2">
        <h2 className="text-xl font-bold">{title}</h2>
        <Link to={link} className="flex items-center gap-1 font-mono text-xs text-gray-600 hover:underline">
          Xem tất cả <ArrowRightIcon size={12} />
        </Link>
      </div>
      <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-5">
        {books.map((b) =>
        <BookCard key={b.id} book={b} />
        )}
      </div>
    </section>);

}

const perks = [
{ icon: TruckIcon, title: 'Giao hàng toàn quốc', text: 'Miễn phí đơn từ 250.000đ' },
{ icon: CreditCardIcon, title: 'Thanh toán', text: 'VNPAY hoặc COD' },
{ icon: AwardIcon, title: 'Tích điểm F-Point', text: 'Nâng hạng thành viên' },
{ icon: ShieldCheckIcon, title: 'Đổi trả 7 ngày', text: 'Sách lỗi in ấn' }];


export function Home() {
  const { books } = useStore();
  const visible = books.filter((b) => !b.isDeleted);
  const bestSellers = [...visible].sort((a, b) => b.reviewCount - a.reviewCount).slice(0, 5);
  const newest = [...visible].sort((a, b) => b.publishYear - a.publishYear).slice(0, 5);
  const roots = categories.filter((c) => c.parentCategoryId === null);

  return (
    <div>
      <div className="grid gap-4 lg:grid-cols-[220px_1fr_280px]">
        <nav className="hidden rounded-md border border-gray-300 bg-white p-3 lg:block" aria-label="Danh mục nổi bật">
          <p className="mb-2 px-2 font-mono text-[11px] uppercase tracking-wider text-gray-500">Danh mục</p>
          {roots.map((c) =>
          <Link
            key={c.id}
            to={`/books?category=${c.id}`}
            className="flex items-center justify-between rounded px-2 py-2 text-sm text-gray-700 hover:bg-gray-100">
            
              {c.name}
              <ArrowRightIcon size={12} className="text-gray-400" />
            </Link>
          )}
        </nav>

        <div className="relative overflow-hidden rounded-md border border-gray-300 bg-white">
          <ImageBox label="Banner khuyến mãi (Carousel)" className="h-full min-h-[260px] w-full border-0" />
          <div className="absolute left-8 top-1/2 max-w-sm -translate-y-1/2 rounded border border-gray-300 bg-white p-5">
            <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Tháng 10 · Mã FAHASA20</p>
            <h1 className="mt-1 text-3xl font-extrabold leading-tight">Tuần lễ sách mới</h1>
            <p className="mt-2 text-sm text-gray-600">Giảm đến 30% cho hơn 500 đầu sách văn học.</p>
            <div className="mt-4">
              <Link to="/books">
                <Button rightIcon={<ArrowRightIcon size={14} />}>Mua ngay</Button>
              </Link>
            </div>
          </div>
        </div>

        <div className="hidden flex-col gap-4 lg:flex">
          <ImageBox label="Banner phụ 1" className="flex-1 bg-white" />
          <ImageBox label="Banner phụ 2" className="flex-1 bg-white" />
        </div>
      </div>

      <div className="mt-4 grid grid-cols-2 gap-3 md:grid-cols-4">
        {perks.map(({ icon: Icon, title, text }) =>
        <div key={title} className="flex items-center gap-3 rounded-md border border-gray-300 bg-white px-4 py-3">
            <Icon size={20} className="text-gray-500" />
            <div>
              <p className="text-sm font-semibold">{title}</p>
              <p className="font-mono text-[11px] text-gray-500">{text}</p>
            </div>
          </div>
        )}
      </div>

      <Note className="mt-4">
        Trang chủ: chỉ lấy sách IsDeleted = 0. “Bán chạy” sắp theo lượt bán/ReviewCount; điểm sao đọc trực tiếp từ
        AverageRating (lưu cứng, không tính lại khi tải trang).
      </Note>

      <Shelf title="Sách bán chạy" books={bestSellers} link="/books" />
      <Shelf title="Mới phát hành" books={newest} link="/books" />
    </div>);

}