import React from 'react';
import { Link } from 'react-router-dom';
import { CreditCardIcon, LoaderIcon, MapPinIcon, PlusIcon, TagIcon, TruckIcon, XIcon } from 'lucide-react';
import { Button } from '../components/Button';
import { Input } from '../components/Input';
import { Checkbox } from '../components/Checkbox';
import { Radio, RadioGroup } from '../components/RadioGroup';
import { ImageBox } from '../components/wireframe/ImageBox';
import { Note } from '../components/wireframe/Note';
import { CheckoutSteps } from '../components/checkout/CheckoutSteps';
import { useCheckout } from '../hooks/useCheckout';
import { formatVnd } from '../utils/format';

function Panel({ icon, title, children }: {icon: React.ReactNode;title: string;children: React.ReactNode;}) {
  return (
    <section className="rounded-md border border-gray-300 bg-white p-5" aria-label={title}>
      <h2 className="mb-4 flex items-center gap-2 font-bold">
        <span className="text-gray-500">{icon}</span>
        {title}
      </h2>
      {children}
    </section>);

}

export function Checkout() {
  const c = useCheckout();

  if (c.lines.length === 0 && c.phase === 'idle') {
    return (
      <div className="rounded-md border border-dashed border-gray-400 bg-white py-20 text-center">
        <p className="text-lg font-semibold">Không có sản phẩm để đặt hàng</p>
        <Link to="/books" className="mt-3 inline-block text-sm underline">
          Quay lại mua sắm
        </Link>
      </div>);

  }

  return (
    <div>
      <CheckoutSteps current={1} />

      {c.phase === 'redirecting' &&
      <div className="fixed inset-0 z-40 flex items-center justify-center bg-white/80" role="status">
          <div className="rounded-md border border-gray-400 bg-white px-8 py-6 text-center">
            <LoaderIcon size={24} className="mx-auto animate-spin text-gray-500" />
            <p className="mt-3 font-semibold">Đang chuyển đến cổng thanh toán VNPAY…</p>
            <p className="mt-1 font-mono text-xs text-gray-500">PaymentTransactions.Status = Pending → Success / Failed</p>
          </div>
        </div>
      }

      <div className="mt-6 grid gap-6 lg:grid-cols-[1fr_380px]">
        <div className="space-y-6">
          <Panel icon={<MapPinIcon size={18} />} title="Địa chỉ giao hàng">
            <RadioGroup value={c.addressId} onChange={c.setAddressId} spacing="loose">
              {c.addresses.map((a) =>
              <Radio key={a.id} value={String(a.id)}>
                  <span className="block">
                    <span className="font-semibold">{a.receiverName}</span>
                    <span className="mx-2 text-gray-300">|</span>
                    <span className="font-mono text-xs">{a.phone}</span>
                    {a.isDefault &&
                  <span className="ml-2 rounded-sm border border-gray-400 px-1.5 py-px font-mono text-[10px] text-gray-600">
                        Mặc định
                      </span>
                  }
                    <span className="mt-0.5 block text-sm text-gray-600">{a.address}</span>
                  </span>
                </Radio>
              )}
            </RadioGroup>

            {c.showNewAddress ?
            <div className="mt-4 space-y-3 rounded border border-dashed border-gray-400 p-4">
                <div className="grid gap-3 md:grid-cols-2">
                  <Input
                  label="Tên người nhận"
                  value={c.newAddress.receiverName}
                  onChange={(e) => c.setNewAddress({ ...c.newAddress, receiverName: e.target.value })} />
                
                  <Input
                  label="Số điện thoại"
                  value={c.newAddress.phone}
                  onChange={(e) => c.setNewAddress({ ...c.newAddress, phone: e.target.value })} />
                
                </div>
                <Input
                label="Địa chỉ chi tiết"
                placeholder="Số nhà, đường, phường/xã, quận/huyện, tỉnh/thành"
                value={c.newAddress.address}
                onChange={(e) => c.setNewAddress({ ...c.newAddress, address: e.target.value })} />
              
                <Checkbox
                size="sm"
                label="Đặt làm địa chỉ mặc định"
                checked={c.newAddress.isDefault}
                onChange={(e) => c.setNewAddress({ ...c.newAddress, isDefault: e.target.checked })} />
              
                {c.addressError &&
              <p className="text-xs text-red-600" role="alert">
                    {c.addressError}
                  </p>
              }
                <div className="flex gap-2">
                  <Button size="small" onClick={c.saveNewAddress}>
                    Lưu địa chỉ
                  </Button>
                  <Button size="small" variant="tertiary" onClick={() => c.setShowNewAddress(false)}>
                    Hủy
                  </Button>
                </div>
              </div> :

            <div className="mt-4">
                <Button variant="secondary" size="small" leftIcon={<PlusIcon size={14} />} onClick={() => c.setShowNewAddress(true)}>
                  Thêm địa chỉ mới
                </Button>
              </div>
            }
            <Note className="mt-4">ShippingAddresses.IsDefault: mỗi người dùng tối đa 1 địa chỉ mặc định.</Note>
          </Panel>

          <Panel icon={<CreditCardIcon size={18} />} title="Phương thức thanh toán">
            <RadioGroup value={c.paymentMethod} onChange={(v) => c.setPaymentMethod(v as 'VNPAY' | 'COD')} spacing="loose">
              <Radio value="COD">
                <span className="block">
                  <span className="font-semibold">Thanh toán khi nhận hàng (COD)</span>
                  <span className="block text-sm text-gray-600">Trả tiền mặt cho nhân viên giao hàng</span>
                </span>
              </Radio>
              <Radio value="VNPAY">
                <span className="block">
                  <span className="font-semibold">Ví VNPAY / Thẻ ATM / QR</span>
                  <span className="block text-sm text-gray-600">Chuyển đến cổng VNPAY để thanh toán</span>
                </span>
              </Radio>
            </RadioGroup>
            <Note className="mt-4">PaymentTransactions.Method: VNPAY hoặc COD · Status: Pending, Success, Failed</Note>
          </Panel>

          <Panel icon={<TruckIcon size={18} />} title="Sản phẩm đặt mua">
            <ul className="divide-y divide-dashed divide-gray-200">
              {c.lines.map(({ book, quantity }) =>
              <li key={book.id} className="flex items-center gap-4 py-3">
                  <ImageBox className="h-16 w-12 shrink-0" label="" />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-semibold">{book.title}</p>
                    <p className="font-mono text-[11px] text-gray-500">
                      {formatVnd(book.salePrice)} × {quantity}
                    </p>
                  </div>
                  <p className="text-sm font-bold">{formatVnd(book.salePrice * quantity)}</p>
                </li>
              )}
            </ul>
            <Note className="mt-3">OrderDetails.UnitPrice = SalePrice tại thời điểm đặt (Snapshot), không đổi khi giá sách thay đổi.</Note>
          </Panel>
        </div>

        <aside className="h-fit space-y-4 rounded-md border border-gray-300 bg-white p-5 lg:sticky lg:top-32">
          <h2 className="font-bold">Đơn hàng</h2>

          <div>
            <p className="mb-1.5 flex items-center gap-1.5 font-mono text-xs text-gray-500">
              <TagIcon size={12} /> Mã khuyến mãi
            </p>
            {c.promo ?
            <div className="flex items-center justify-between rounded border border-gray-400 bg-gray-50 px-3 py-2">
                <div>
                  <p className="font-mono text-sm font-semibold">{c.promo.code}</p>
                  <p className="text-xs text-gray-500">{c.promo.description}</p>
                </div>
                <button type="button" onClick={c.removePromo} className="rounded p-1 text-gray-500 hover:bg-gray-200" aria-label="Bỏ mã">
                  <XIcon size={14} />
                </button>
              </div> :

            <div className="flex items-start gap-2">
                <div className="flex-1">
                  <Input
                  size="small"
                  placeholder="VD: FAHASA20"
                  aria-label="Mã khuyến mãi"
                  value={c.promoInput}
                  onChange={(e) => c.setPromoInput(e.target.value)}
                  error={c.promoError || undefined} />
                
                </div>
                <Button size="small" variant="secondary" onClick={c.applyPromo} disabled={!c.promoInput.trim()}>
                  Áp dụng
                </Button>
              </div>
            }
            <Note className="mt-2">Promotions.Code Unique · chỉ hợp lệ khi StartDate ≤ hôm nay ≤ EndDate.</Note>
          </div>

          <dl className="space-y-2 border-t border-dashed border-gray-300 pt-4 text-sm">
            <div className="flex justify-between">
              <dt className="text-gray-600">Tạm tính</dt>
              <dd>{formatVnd(c.subtotal)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-gray-600">Phí vận chuyển</dt>
              <dd>{c.shippingFee === 0 ? 'Miễn phí' : formatVnd(c.shippingFee)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-gray-600">Giảm giá</dt>
              <dd>-{formatVnd(c.discount)}</dd>
            </div>
          </dl>
          <div className="flex items-baseline justify-between border-t border-gray-300 pt-3">
            <span className="font-semibold">Tổng thanh toán</span>
            <span className="text-2xl font-extrabold">{formatVnd(c.total)}</span>
          </div>
          <p className="font-mono text-[11px] text-gray-500">+{c.earnedPoints} F-Point sau khi đơn hoàn thành</p>

          {c.addressError && !c.showNewAddress &&
          <p className="text-xs text-red-600" role="alert">
              {c.addressError}
            </p>
          }
          <Button size="large" className="w-full" loading={c.phase !== 'idle'} onClick={c.submit}>
            {c.paymentMethod === 'VNPAY' ? 'Thanh toán qua VNPAY' : 'Đặt hàng'}
          </Button>
          <Note>
            Khi đặt: tạo Orders (Status = Pending, OrderCode Unique) + OrderDetails + PaymentTransactions, trừ StockQuantity,
            xóa CartItems.
          </Note>
        </aside>
      </div>
    </div>);

}