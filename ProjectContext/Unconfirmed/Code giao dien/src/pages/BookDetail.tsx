import React, { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { BookmarkPlusIcon, CheckIcon, ShoppingCartIcon, ZapIcon } from 'lucide-react';
import { Button } from '../components/Button';
import { Select } from '../components/Select';
import { Tab, TabList, TabPanel, Tabs } from '../components/Tabs';
import { BookCard } from '../components/BookCard';
import { ImageBox } from '../components/wireframe/ImageBox';
import { Note } from '../components/wireframe/Note';
import { RatingStars } from '../components/RatingStars';
import { QuantityStepper } from '../components/QuantityStepper';
import { ReviewSection } from '../components/book/ReviewSection';
import { useStore } from '../contexts/StoreContext';
import { authors, categories, publishers } from '../data/catalog';
import { discountPercent, formatVnd } from '../utils/format';

const trackingOptions = [
{ value: 'WantToRead', label: 'Muốn đọc' },
{ value: 'CurrentlyReading', label: 'Đang đọc' },
{ value: 'Read', label: 'Đã đọc' }];


export function BookDetail() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { books, addToCart } = useStore();
  const book = books.find((b) => b.id === Number(id));
  const [qty, setQty] = useState(1);
  const [added, setAdded] = useState(false);

  useEffect(() => {
    setQty(1);
    window.scrollTo({ top: 0 });
  }, [id]);

  if (!book || book.isDeleted) {
    return (
      <div className="rounded-md border border-dashed border-gray-400 bg-white py-20 text-center">
        <p className="text-lg font-semibold">Sách không tồn tại hoặc đã ngừng kinh doanh</p>
        <p className="mt-1 font-mono text-xs text-gray-500">IsDeleted = 1 → trả về trang 404</p>
        <Link to="/books" className="mt-4 inline-block text-sm underline">
          Quay lại danh sách
        </Link>
      </div>);

  }

  const outOfStock = book.stockQuantity === 0;
  const percent = discountPercent(book.originalPrice, book.salePrice);
  const bookAuthors = authors.filter((a) => book.authorIds.includes(a.id));
  const publisher = publishers.find((p) => p.id === book.publisherId);
  const bookCats = categories.filter((c) => book.categoryIds.includes(c.id));
  const related = books.
  filter((b) => !b.isDeleted && b.id !== book.id && b.categoryIds.some((c) => book.categoryIds.includes(c))).
  slice(0, 5);

  const handleAdd = () => {
    addToCart(book.id, qty);
    setAdded(true);
    setTimeout(() => setAdded(false), 1800);
  };

  const specs = [
  ['ISBN', book.isbn],
  ['SKU', book.sku],
  ['Tác giả', bookAuthors.map((a) => a.fullName).join(', ')],
  ['Nhà xuất bản', publisher?.name ?? '—'],
  ['Năm xuất bản', String(book.publishYear)],
  ['Số trang', String(book.pages)],
  ['Danh mục', bookCats.map((c) => c.name).join(' › ')]];


  return (
    <div>
      <nav className="mb-4 font-mono text-xs text-gray-500" aria-label="Breadcrumb">
        <Link to="/" className="hover:underline">Trang chủ</Link> /{' '}
        <Link to="/books" className="hover:underline">Sách</Link> /{' '}
        <span className="text-gray-800">{book.title}</span>
      </nav>

      <section className="grid gap-8 rounded-md border border-gray-300 bg-white p-6 lg:grid-cols-[360px_1fr]">
        <div>
          <ImageBox className="aspect-[3/4] w-full" label="Ảnh bìa chính" />
          <div className="mt-3 grid grid-cols-4 gap-2">
            {[1, 2, 3, 4].map((n) =>
            <ImageBox key={n} className="aspect-square" label={`${n}`} />
            )}
          </div>
        </div>

        <div className="min-w-0">
          <div className="flex flex-wrap gap-2">
            {bookCats.map((c) =>
            <span key={c.id} className="rounded-sm border border-gray-300 px-2 py-0.5 font-mono text-[11px] text-gray-600">
                {c.name}
              </span>
            )}
          </div>
          <h1 className="mt-3 text-3xl font-extrabold leading-tight">{book.title}</h1>
          <p className="mt-2 text-sm text-gray-600">
            Tác giả: <span className="font-semibold text-gray-800">{bookAuthors.map((a) => a.fullName).join(', ')}</span>
            <span className="mx-2 text-gray-300">|</span>
            NXB: <span className="font-semibold text-gray-800">{publisher?.name}</span>
          </p>
          <div className="mt-3 flex items-center gap-2">
            <RatingStars value={book.averageRating} size={16} />
            <span className="text-sm font-semibold">{book.averageRating.toFixed(1)}</span>
            <span className="font-mono text-xs text-gray-500">({book.reviewCount} đánh giá)</span>
          </div>

          <div className="mt-5 flex items-baseline gap-3 rounded border border-gray-200 bg-gray-50 px-4 py-3">
            <span className="text-3xl font-extrabold">{formatVnd(book.salePrice)}</span>
            {percent > 0 &&
            <>
                <span className="font-mono text-sm text-gray-400 line-through">{formatVnd(book.originalPrice)}</span>
                <span className="rounded-sm bg-gray-800 px-1.5 py-0.5 font-mono text-xs text-white">-{percent}%</span>
              </>
            }
          </div>
          <Note className="mt-2">OriginalPrice &gt; 0 · SalePrice &gt; 0 và SalePrice ≤ OriginalPrice</Note>

          <div className="mt-5 flex flex-wrap items-center gap-4">
            <span className="font-mono text-xs text-gray-500">Số lượng</span>
            <QuantityStepper value={qty} max={book.stockQuantity} onChange={setQty} disabled={outOfStock} />
            <span className={`font-mono text-xs ${outOfStock ? 'text-red-600' : 'text-gray-500'}`}>
              {outOfStock ?
              'Hết hàng' :
              book.stockQuantity <= 10 ?
              `Chỉ còn ${book.stockQuantity} cuốn` :
              `Còn ${book.stockQuantity} cuốn`}
            </span>
          </div>

          <div className="mt-5 flex flex-wrap gap-3">
            <Button
              size="large"
              variant="secondary"
              disabled={outOfStock}
              onClick={handleAdd}
              leftIcon={added ? <CheckIcon size={16} /> : <ShoppingCartIcon size={16} />}>
              
              {added ? 'Đã thêm vào giỏ' : 'Thêm vào giỏ hàng'}
            </Button>
            <Button
              size="large"
              disabled={outOfStock}
              leftIcon={<ZapIcon size={16} />}
              onClick={() => {
                addToCart(book.id, qty);
                navigate('/cart');
              }}>
              
              Mua ngay
            </Button>
          </div>
          <Note className="mt-2">
            StockQuantity = 0 → khóa cả 2 nút. Số lượng chọn: 1 ≤ Quantity ≤ StockQuantity (CartItems.Quantity &gt; 0).
          </Note>

          <div className="mt-6 flex flex-wrap items-end gap-3 border-t border-dashed border-gray-300 pt-5">
            <div className="w-48">
              <Select label="Tủ sách của tôi" options={trackingOptions} placeholder="+ Thêm vào tủ sách" />
            </div>
            <Button variant="tertiary" leftIcon={<BookmarkPlusIcon size={16} />}>
              Thêm vào Reading List
            </Button>
          </div>
          <Note label="MODULE 4" className="mt-2">
            UserBookTrackings.Status: WantToRead / CurrentlyReading / Read
          </Note>
        </div>
      </section>

      <section className="mt-6 rounded-md border border-gray-300 bg-white p-6">
        <Tabs defaultTab="reviews" variant="underlined">
          <TabList>
            <Tab id="desc">Mô tả</Tab>
            <Tab id="specs">Thông tin chi tiết</Tab>
            <Tab id="reviews">Đánh giá ({book.reviewCount})</Tab>
          </TabList>
          <TabPanel id="desc">
            <p className="max-w-3xl py-5 text-sm leading-relaxed text-gray-700">{book.description}</p>
          </TabPanel>
          <TabPanel id="specs">
            <dl className="grid max-w-2xl grid-cols-[160px_1fr] gap-y-2 py-5 text-sm">
              {specs.map(([k, v]) =>
              <React.Fragment key={k}>
                  <dt className="font-mono text-xs text-gray-500">{k}</dt>
                  <dd>{v}</dd>
                </React.Fragment>
              )}
            </dl>
          </TabPanel>
          <TabPanel id="reviews">
            <div className="py-5">
              <ReviewSection key={book.id} book={book} />
            </div>
          </TabPanel>
        </Tabs>
      </section>

      {related.length > 0 &&
      <section className="mt-10" aria-label="Sách cùng danh mục">
          <h2 className="mb-4 border-b border-gray-300 pb-2 text-xl font-bold">Sách cùng danh mục</h2>
          <div className="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-5">
            {related.map((b) =>
          <BookCard key={b.id} book={b} />
          )}
          </div>
        </section>
      }
    </div>);

}