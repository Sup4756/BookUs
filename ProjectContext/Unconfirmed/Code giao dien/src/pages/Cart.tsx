import React from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { AlertTriangleIcon, ArrowRightIcon, ShoppingCartIcon, Trash2Icon } from 'lucide-react';
import { Button } from '../components/Button';
import { ImageBox } from '../components/wireframe/ImageBox';
import { Note } from '../components/wireframe/Note';
import { QuantityStepper } from '../components/QuantityStepper';
import { CheckoutSteps } from '../components/checkout/CheckoutSteps';
import { useStore } from '../contexts/StoreContext';
import { formatVnd } from '../utils/format';

export function Cart() {
  const { cart, books, updateQuantity, removeFromCart } = useStore();
  const navigate = useNavigate();

  const lines = cart.
  map((item) => ({ item, book: books.find((b) => b.id === item.bookId) })).
  filter((l): l is {item: typeof l.item;book: NonNullable<typeof l.book>;} => Boolean(l.book));
  const invalid = lines.filter((l) => l.book.isDeleted || l.book.stockQuantity < l.item.quantity);
  const subtotal = lines.reduce((s, l) => s + l.book.salePrice * l.item.quantity, 0);

  if (lines.length === 0) {
    return (
      <div>
        <CheckoutSteps current={0} />
        <div className="mt-6 flex flex-col items-center rounded-md border border-dashed border-gray-400 bg-white py-20 text-center">
          <ShoppingCartIcon size={36} className="text-gray-400" />
          <p className="mt-3 text-lg font-semibold">Giỏ hàng của bạn đang trống</p>
          <p className="mt-1 font-mono text-xs text-gray-500">Khám phá hàng nghìn đầu sách hấp dẫn</p>
          <div className="mt-5">
            <Link to="/books">
              <Button>Tiếp tục mua sắm</Button>
            </Link>
          </div>
        </div>
      </div>);

  }

  return (
    <div>
      <CheckoutSteps current={0} />
      <h1 className="mt-6 text-2xl font-bold">
        Giỏ hàng <span className="font-mono text-base font-normal text-gray-500">({lines.length} sản phẩm)</span>
      </h1>

      <div className="mt-4 grid gap-6 lg:grid-cols-[1fr_340px]">
        <section className="rounded-md border border-gray-300 bg-white" aria-label="Sản phẩm trong giỏ">
          <div className="hidden grid-cols-[1fr_120px_140px_120px_40px] gap-4 border-b border-gray-200 px-5 py-3 font-mono text-[11px] uppercase tracking-wider text-gray-500 md:grid">
            <span>Sản phẩm</span>
            <span>Đơn giá</span>
            <span>Số lượng</span>
            <span className="text-right">Thành tiền</span>
            <span />
          </div>
          {lines.map(({ item, book }) => {
            const overStock = book.stockQuantity < item.quantity;
            return (
              <div
                key={book.id}
                className="grid grid-cols-[1fr_auto] items-center gap-4 border-b border-dashed border-gray-200 px-5 py-4 last:border-0 md:grid-cols-[1fr_120px_140px_120px_40px]">
                
                <div className="flex items-center gap-4">
                  <ImageBox className="h-20 w-16 shrink-0" label="" />
                  <div className="min-w-0">
                    <Link to={`/books/${book.id}`} className="line-clamp-2 text-sm font-semibold hover:underline">
                      {book.title}
                    </Link>
                    <p className="mt-0.5 font-mono text-[11px] text-gray-500">SKU: {book.sku}</p>
                    {overStock &&
                    <p className="mt-1 flex items-center gap-1 text-xs text-red-600">
                        <AlertTriangleIcon size={12} />
                        {book.stockQuantity === 0 ? 'Sản phẩm đã hết hàng' : `Chỉ còn ${book.stockQuantity} cuốn`}
                      </p>
                    }
                  </div>
                </div>
                <div className="hidden md:block">
                  <p className="text-sm font-semibold">{formatVnd(book.salePrice)}</p>
                  {book.salePrice < book.originalPrice &&
                  <p className="font-mono text-[11px] text-gray-400 line-through">{formatVnd(book.originalPrice)}</p>
                  }
                </div>
                <div className="hidden md:block">
                  <QuantityStepper
                    value={item.quantity}
                    max={book.stockQuantity}
                    onChange={(v) => updateQuantity(book.id, v)}
                    disabled={book.stockQuantity === 0} />
                  
                </div>
                <p className="text-right text-sm font-bold">{formatVnd(book.salePrice * item.quantity)}</p>
                <button
                  type="button"
                  onClick={() => removeFromCart(book.id)}
                  className="hidden justify-self-end rounded p-1.5 text-gray-400 hover:bg-gray-100 hover:text-gray-700 md:block"
                  aria-label={`Xóa ${book.title} khỏi giỏ`}>
                  
                  <Trash2Icon size={16} />
                </button>
              </div>);

          })}
          <div className="space-y-2 border-t border-gray-200 p-4">
            <Note>ShoppingCarts.UserId là Unique → mỗi người dùng chỉ có 1 giỏ hàng (lưu theo tài khoản).</Note>
            <Note>CartItems.Quantity &gt; 0 và không vượt StockQuantity. Giá hiển thị là SalePrice hiện tại.</Note>
          </div>
        </section>

        <aside className="h-fit space-y-4 rounded-md border border-gray-300 bg-white p-5 lg:sticky lg:top-32">
          <h2 className="font-bold">Tóm tắt giỏ hàng</h2>
          <dl className="space-y-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-gray-600">Tạm tính</dt>
              <dd className="font-semibold">{formatVnd(subtotal)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-gray-600">Phí vận chuyển</dt>
              <dd className="font-mono text-xs text-gray-500">Tính ở bước sau</dd>
            </div>
          </dl>
          <div className="flex items-baseline justify-between border-t border-dashed border-gray-300 pt-3">
            <span className="font-semibold">Tổng cộng</span>
            <span className="text-2xl font-extrabold">{formatVnd(subtotal)}</span>
          </div>
          {invalid.length > 0 &&
          <p className="rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700" role="alert">
              Có {invalid.length} sản phẩm không đủ tồn kho. Vui lòng cập nhật trước khi đặt hàng.
            </p>
          }
          <Button
            size="large"
            className="w-full"
            disabled={invalid.length > 0}
            rightIcon={<ArrowRightIcon size={16} />}
            onClick={() => navigate('/checkout')}>
            
            Tiến hành đặt hàng
          </Button>
          <Link to="/books" className="block text-center font-mono text-xs text-gray-600 hover:underline">
            ← Tiếp tục mua sắm
          </Link>
          <Note>Chưa đăng nhập → chuyển sang màn Đăng nhập, sau đó quay lại bước Đặt hàng.</Note>
        </aside>
      </div>
    </div>);

}