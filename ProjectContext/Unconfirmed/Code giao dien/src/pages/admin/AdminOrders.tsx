import React, { useMemo, useState } from 'react';
import { ArrowRightIcon, ReceiptIcon, SearchIcon, XIcon } from 'lucide-react';
import { Button } from '../../components/Button';
import { Input } from '../../components/Input';
import { Badge } from '../../components/Badge';
import { Note } from '../../components/wireframe/Note';
import { OrderStatusBadge } from '../../components/OrderStatusBadge';
import { OrderTimeline } from '../../components/OrderTimeline';
import { useStore } from '../../contexts/StoreContext';
import { formatVnd, nextOrderStatus, orderStatusLabel } from '../../utils/format';
import type { OrderStatus } from '../../types/order';

const tabs: (OrderStatus | 'All')[] = ['All', 'Pending', 'Processing', 'Shipping', 'Completed', 'Cancelled'];

export function AdminOrders() {
  const { orders, updateOrderStatus } = useStore();
  const [tab, setTab] = useState<OrderStatus | 'All'>('All');
  const [query, setQuery] = useState('');
  const [selectedId, setSelectedId] = useState<number | null>(orders[0]?.id ?? null);
  const [confirmCancel, setConfirmCancel] = useState(false);

  const rows = useMemo(() => {
    const q = query.trim().toLowerCase();
    return orders.filter((o) => {
      if (tab !== 'All' && o.status !== tab) return false;
      if (q && !o.orderCode.toLowerCase().includes(q) && !o.phone.replace(/\s/g, '').includes(q.replace(/\s/g, '')) && !o.customerName.toLowerCase().includes(q)) return false;
      return true;
    });
  }, [orders, tab, query]);

  const selected = orders.find((o) => o.id === selectedId) ?? null;
  const next = selected ? nextOrderStatus(selected.status) : null;
  const canCancel = selected && (selected.status === 'Pending' || selected.status === 'Processing');

  return (
    <div>
      <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Quản trị / Đơn hàng</p>
      <h1 className="text-2xl font-bold">Quản lý đơn hàng</h1>

      <div className="mt-6 flex flex-wrap gap-2" role="tablist" aria-label="Lọc theo trạng thái">
        {tabs.map((t) => {
          const count = t === 'All' ? orders.length : orders.filter((o) => o.status === t).length;
          return (
            <button
              key={t}
              type="button"
              role="tab"
              aria-selected={tab === t}
              onClick={() => setTab(t)}
              className={`flex items-center gap-2 rounded border px-3 py-1.5 text-sm ${
              tab === t ? 'border-gray-900 bg-gray-900 text-white' : 'border-gray-300 bg-white text-gray-700 hover:bg-gray-50'}`
              }>
              
              {t === 'All' ? 'Tất cả' : orderStatusLabel[t]}
              <span className={`rounded-sm px-1.5 font-mono text-[10px] ${tab === t ? 'bg-white/20' : 'bg-gray-100'}`}>{count}</span>
            </button>);

        })}
      </div>

      <div className="mt-4 grid gap-6 xl:grid-cols-[1fr_420px]">
        <section className="rounded-md border border-gray-300 bg-white">
          <div className="border-b border-gray-200 p-4">
            <Input
              aria-label="Tìm đơn hàng"
              placeholder="Tìm theo mã đơn, tên hoặc SĐT khách hàng..."
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              startAdornment={<SearchIcon size={16} />} />
            
          </div>
          <div className="overflow-x-auto">
            <table className="w-full min-w-[720px] text-sm">
              <thead>
                <tr className="border-b border-gray-200 text-left font-mono text-[11px] uppercase tracking-wider text-gray-500">
                  <th className="px-4 py-3 font-normal">Mã đơn</th>
                  <th className="px-4 py-3 font-normal">Khách hàng</th>
                  <th className="px-4 py-3 font-normal">Ngày đặt</th>
                  <th className="px-4 py-3 text-right font-normal">Tổng tiền</th>
                  <th className="px-4 py-3 font-normal">Thanh toán</th>
                  <th className="px-4 py-3 font-normal">Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {rows.length === 0 &&
                <tr>
                    <td colSpan={6} className="py-16 text-center font-mono text-xs text-gray-500">Không có đơn hàng</td>
                  </tr>
                }
                {rows.map((o) =>
                <tr
                  key={o.id}
                  onClick={() => {
                    setSelectedId(o.id);
                    setConfirmCancel(false);
                  }}
                  className={`cursor-pointer border-b border-dashed border-gray-200 ${o.id === selectedId ? 'bg-gray-100' : 'hover:bg-gray-50'}`}>
                  
                    <td className="px-4 py-3">
                      <button type="button" className="font-mono text-xs font-medium hover:underline">
                        {o.orderCode}
                      </button>
                    </td>
                    <td className="px-4 py-3">
                      <p className="font-medium">{o.customerName}</p>
                      <p className="font-mono text-[11px] text-gray-500">{o.phone}</p>
                    </td>
                    <td className="px-4 py-3 font-mono text-xs text-gray-600">{o.createdAt}</td>
                    <td className="px-4 py-3 text-right font-semibold">{formatVnd(o.totalAmount)}</td>
                    <td className="px-4 py-3">
                      <p className="font-mono text-xs">{o.paymentMethod}</p>
                      <p className={`font-mono text-[11px] ${o.paymentStatus === 'Success' ? 'text-gray-700' : o.paymentStatus === 'Failed' ? 'text-red-600' : 'text-gray-400'}`}>
                        {o.paymentStatus}
                      </p>
                    </td>
                    <td className="px-4 py-3"><OrderStatusBadge status={o.status} /></td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </section>

        {selected ?
        <aside className="h-fit rounded-md border border-gray-300 bg-white p-5 xl:sticky xl:top-8" aria-label="Chi tiết đơn hàng">
            <div className="flex items-start justify-between">
              <div>
                <p className="font-mono text-[11px] text-gray-500">Đơn hàng #{selected.id}</p>
                <h2 className="font-mono text-base font-bold">{selected.orderCode}</h2>
              </div>
              <OrderStatusBadge status={selected.status} />
            </div>
            <div className="mt-5">
              <OrderTimeline status={selected.status} />
            </div>

            <div className="mt-5 space-y-1 border-t border-dashed border-gray-300 pt-4 text-sm">
              <p className="font-semibold">{selected.customerName} · <span className="font-mono text-xs">{selected.phone}</span></p>
              <p className="text-gray-600">{selected.address}</p>
              <div className="flex items-center gap-2 pt-1">
                <Badge variant="secondary" style="bordered" size="small">{selected.paymentMethod}</Badge>
                <span className="font-mono text-[11px] text-gray-500">Payment: {selected.paymentStatus}</span>
              </div>
            </div>

            <ul className="mt-4 divide-y divide-dashed divide-gray-200 border-t border-gray-200">
              {selected.items.map((i) =>
            <li key={i.bookId} className="flex justify-between gap-3 py-2.5 text-sm">
                  <span className="min-w-0">
                    <span className="block truncate">{i.title}</span>
                    <span className="font-mono text-[11px] text-gray-500">{formatVnd(i.unitPrice)} × {i.quantity}</span>
                  </span>
                  <span className="font-semibold">{formatVnd(i.unitPrice * i.quantity)}</span>
                </li>
            )}
            </ul>
            <dl className="space-y-1 border-t border-gray-200 pt-3 text-sm">
              <div className="flex justify-between"><dt className="text-gray-600">Vận chuyển</dt><dd>{formatVnd(selected.shippingFee)}</dd></div>
              <div className="flex justify-between">
                <dt className="text-gray-600">Giảm giá {selected.promotionCode && <span className="font-mono text-[11px]">({selected.promotionCode})</span>}</dt>
                <dd>-{formatVnd(selected.discount)}</dd>
              </div>
              <div className="flex justify-between pt-1 text-base font-bold"><dt>Tổng</dt><dd>{formatVnd(selected.totalAmount)}</dd></div>
            </dl>

            <div className="mt-5 space-y-2 border-t border-dashed border-gray-300 pt-4">
              <p className="font-mono text-[11px] uppercase tracking-wider text-gray-500">Cập nhật trạng thái</p>
              {next ?
            <Button className="w-full" rightIcon={<ArrowRightIcon size={14} />} onClick={() => updateOrderStatus(selected.id, next)}>
                  Chuyển sang “{orderStatusLabel[next]}”
                </Button> :

            <p className="text-sm text-gray-500">Đơn hàng đã kết thúc — không thể cập nhật.</p>
            }
              {canCancel && (
            confirmCancel ?
            <div className="flex items-center gap-2 rounded border border-dashed border-gray-400 p-2">
                    <span className="flex-1 text-xs">Hủy đơn & hoàn tồn kho?</span>
                    <Button size="small" variant="destructive" onClick={() => {updateOrderStatus(selected.id, 'Cancelled');setConfirmCancel(false);}}>
                      Hủy đơn
                    </Button>
                    <Button size="small" variant="tertiary" onClick={() => setConfirmCancel(false)}>Không</Button>
                  </div> :

            <Button variant="secondary" className="w-full" leftIcon={<XIcon size={14} />} onClick={() => setConfirmCancel(true)}>
                    Hủy đơn hàng
                  </Button>)
            }
            </div>
            <Note className="mt-4">
              Luồng: Pending → Processing → Shipping → Completed. Admin chỉ hủy khi chưa giao (Pending/Processing). COD
              chuyển Payment = Success khi Completed.
            </Note>
          </aside> :

        <div className="flex flex-col items-center justify-center rounded-md border border-dashed border-gray-400 bg-white py-20">
            <ReceiptIcon size={28} className="text-gray-400" />
            <p className="mt-2 font-mono text-xs text-gray-500">Chọn đơn hàng để xem chi tiết</p>
          </div>
        }
      </div>
    </div>);

}