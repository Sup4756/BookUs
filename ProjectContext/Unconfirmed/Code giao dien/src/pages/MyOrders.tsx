import React, { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CheckCircle2Icon, PackageIcon } from 'lucide-react';
import { Button } from '../components/Button';
import { Select } from '../components/Select';
import { Note } from '../components/wireframe/Note';
import { OrderStatusBadge } from '../components/OrderStatusBadge';
import { OrderTimeline } from '../components/OrderTimeline';
import { useStore } from '../contexts/StoreContext';
import { formatVnd, orderStatusLabel } from '../utils/format';
import type { OrderStatus } from '../types/order';

const CUSTOMER = 'Nguyễn Văn Thái';
const filters: (OrderStatus | 'All')[] = ['All', 'Pending', 'Processing', 'Shipping', 'Completed', 'Cancelled'];
const cancelReasons = [
{ value: 'change', label: 'Muốn đổi sản phẩm / số lượng' },
{ value: 'address', label: 'Muốn đổi địa chỉ giao hàng' },
{ value: 'other', label: 'Lý do khác' }];


export function MyOrders() {
  const { orders, updateOrderStatus } = useStore();
  const [params] = useSearchParams();
  const placedId = Number(params.get('placed')) || null;
  const mine = orders.filter((o) => o.customerName === CUSTOMER || o.id === placedId);
  const [filter, setFilter] = useState<OrderStatus | 'All'>('All');
  const [selectedId, setSelectedId] = useState<number | null>(placedId ?? mine[0]?.id ?? null);
  const [confirmCancel, setConfirmCancel] = useState(false);

  const list = filter === 'All' ? mine : mine.filter((o) => o.status === filter);
  const selected = mine.find((o) => o.id === selectedId) ?? null;
  const placed = placedId ? mine.find((o) => o.id === placedId) : null;

  return (
    <div>
      {placed &&
      <div className="mb-6 flex flex-wrap items-center gap-4 rounded-md border border-gray-400 bg-white px-5 py-4" role="status">
          <CheckCircle2Icon size={28} className="text-gray-700" />
          <div className="flex-1">
            <p className="font-bold">Đặt hàng thành công!</p>
            <p className="font-mono text-xs text-gray-500">
              Mã đơn {placed.orderCode} ·{' '}
              {placed.paymentMethod === 'VNPAY' ? 'Đã thanh toán qua VNPAY' : 'Thanh toán khi nhận hàng'}
            </p>
          </div>
          <Link to="/books">
            <Button variant="secondary" size="small">
              Tiếp tục mua sắm
            </Button>
          </Link>
        </div>
      }

      <h1 className="text-2xl font-bold">Đơn hàng của tôi</h1>
      <div className="mt-4 flex flex-wrap gap-2" role="tablist" aria-label="Lọc theo trạng thái">
        {filters.map((f) =>
        <button
          key={f}
          type="button"
          role="tab"
          aria-selected={filter === f}
          onClick={() => setFilter(f)}
          className={`rounded-full border px-3 py-1 font-mono text-xs ${
          filter === f ? 'border-gray-900 bg-gray-900 text-white' : 'border-gray-300 bg-white text-gray-600 hover:bg-gray-50'}`
          }>
          
            {f === 'All' ? 'Tất cả' : orderStatusLabel[f]}
          </button>
        )}
      </div>

      <div className="mt-4 grid gap-6 lg:grid-cols-[360px_1fr]">
        <ul className="space-y-2" aria-label="Danh sách đơn hàng">
          {list.length === 0 &&
          <li className="rounded-md border border-dashed border-gray-400 bg-white py-12 text-center font-mono text-xs text-gray-500">
              Không có đơn hàng nào
            </li>
          }
          {list.map((o) =>
          <li key={o.id}>
              <button
              type="button"
              onClick={() => {
                setSelectedId(o.id);
                setConfirmCancel(false);
              }}
              className={`w-full rounded-md border bg-white p-4 text-left ${
              o.id === selectedId ? 'border-gray-900 ring-1 ring-gray-900' : 'border-gray-300 hover:border-gray-500'}`
              }>
              
                <div className="flex items-center justify-between">
                  <span className="font-mono text-xs font-medium">{o.orderCode}</span>
                  <OrderStatusBadge status={o.status} />
                </div>
                <p className="mt-2 truncate text-sm text-gray-700">{o.items.map((i) => i.title).join(', ')}</p>
                <div className="mt-2 flex justify-between font-mono text-[11px] text-gray-500">
                  <span>{o.createdAt}</span>
                  <span className="font-sans text-sm font-bold text-gray-900">{formatVnd(o.totalAmount)}</span>
                </div>
              </button>
            </li>
          )}
        </ul>

        {selected ?
        <section className="rounded-md border border-gray-300 bg-white p-6" aria-label="Chi tiết đơn hàng">
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div>
                <p className="font-mono text-xs text-gray-500">Mã đơn hàng</p>
                <h2 className="text-xl font-bold">{selected.orderCode}</h2>
                <p className="font-mono text-xs text-gray-500">Đặt lúc {selected.createdAt}</p>
              </div>
              <OrderStatusBadge status={selected.status} />
            </div>
            <div className="mt-6">
              <OrderTimeline status={selected.status} />
            </div>

            <div className="mt-6 grid gap-4 border-t border-dashed border-gray-300 pt-5 md:grid-cols-2">
              <div>
                <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Giao đến</p>
                <p className="mt-1 text-sm font-semibold">
                  {selected.customerName} · <span className="font-mono text-xs">{selected.phone}</span>
                </p>
                <p className="text-sm text-gray-600">{selected.address}</p>
              </div>
              <div>
                <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Thanh toán</p>
                <p className="mt-1 text-sm font-semibold">{selected.paymentMethod}</p>
                <p className="text-sm text-gray-600">Trạng thái: {selected.paymentStatus}</p>
              </div>
            </div>

            <table className="mt-5 w-full text-sm">
              <thead>
                <tr className="border-b border-gray-200 text-left font-mono text-[11px] uppercase tracking-wider text-gray-500">
                  <th className="py-2 font-normal">Sách</th>
                  <th className="py-2 text-right font-normal">Đơn giá</th>
                  <th className="py-2 text-right font-normal">SL</th>
                  <th className="py-2 text-right font-normal">Thành tiền</th>
                </tr>
              </thead>
              <tbody>
                {selected.items.map((i) =>
              <tr key={i.bookId} className="border-b border-dashed border-gray-200">
                    <td className="py-2.5">{i.title}</td>
                    <td className="py-2.5 text-right">{formatVnd(i.unitPrice)}</td>
                    <td className="py-2.5 text-right font-mono">{i.quantity}</td>
                    <td className="py-2.5 text-right font-semibold">{formatVnd(i.unitPrice * i.quantity)}</td>
                  </tr>
              )}
              </tbody>
            </table>
            <dl className="ml-auto mt-4 w-64 space-y-1.5 text-sm">
              <div className="flex justify-between"><dt className="text-gray-600">Tạm tính</dt><dd>{formatVnd(selected.subtotal)}</dd></div>
              <div className="flex justify-between"><dt className="text-gray-600">Vận chuyển</dt><dd>{formatVnd(selected.shippingFee)}</dd></div>
              <div className="flex justify-between"><dt className="text-gray-600">Giảm giá</dt><dd>-{formatVnd(selected.discount)}</dd></div>
              <div className="flex justify-between border-t border-gray-300 pt-2 text-base font-bold"><dt>Tổng</dt><dd>{formatVnd(selected.totalAmount)}</dd></div>
            </dl>

            <div className="mt-6 border-t border-dashed border-gray-300 pt-5">
              {selected.status === 'Pending' ?
            confirmCancel ?
            <div className="space-y-3 rounded border border-dashed border-gray-400 p-4">
                    <p className="text-sm font-semibold">Xác nhận hủy đơn {selected.orderCode}?</p>
                    <div className="max-w-sm">
                      <Select options={cancelReasons} placeholder="Chọn lý do hủy" label="Lý do" />
                    </div>
                    <div className="flex gap-2">
                      <Button
                  variant="destructive"
                  size="small"
                  onClick={() => {
                    updateOrderStatus(selected.id, 'Cancelled');
                    setConfirmCancel(false);
                  }}>
                  
                        Xác nhận hủy
                      </Button>
                      <Button variant="tertiary" size="small" onClick={() => setConfirmCancel(false)}>
                        Giữ đơn hàng
                      </Button>
                    </div>
                  </div> :

            <Button variant="secondary" onClick={() => setConfirmCancel(true)}>
                    Hủy đơn hàng
                  </Button> :

            selected.status === 'Completed' ?
            <Link to={`/books/${selected.items[0].bookId}`}>
                  <Button variant="secondary">Viết đánh giá sách</Button>
                </Link> :

            <p className="font-mono text-xs text-gray-500">Đơn hàng không thể hủy ở trạng thái hiện tại.</p>
            }
              <Note className="mt-3">
                Khách chỉ được hủy khi Status = Pending. Hủy → hoàn lại StockQuantity. Đơn Completed mới mở “Đã mua sách”
                cho review.
              </Note>
            </div>
          </section> :

        <div className="flex flex-col items-center justify-center rounded-md border border-dashed border-gray-400 bg-white py-20">
            <PackageIcon size={32} className="text-gray-400" />
            <p className="mt-2 font-mono text-xs text-gray-500">Chọn một đơn hàng để xem chi tiết</p>
          </div>
        }
      </div>
    </div>);

}