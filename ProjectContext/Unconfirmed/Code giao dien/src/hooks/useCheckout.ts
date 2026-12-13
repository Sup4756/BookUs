import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useStore } from '../contexts/StoreContext';
import { promotions, shippingAddresses } from '../data/orders';
import type { PaymentMethod, Promotion, ShippingAddress } from '../types/order';

const TODAY = new Date(2026, 9, 2);
const FREE_SHIP_THRESHOLD = 250000;
const SHIPPING_FEE = 20000;

function parseVnDate(value: string): Date {
  const [d, m, y] = value.split('/').map(Number);
  return new Date(y, m - 1, d, 23, 59, 59);
}

export function useCheckout() {
  const { cart, books, placeOrder } = useStore();
  const navigate = useNavigate();

  const [addresses, setAddresses] = useState<ShippingAddress[]>(shippingAddresses);
  const [addressId, setAddressId] = useState<string>(String(shippingAddresses.find((a) => a.isDefault)?.id ?? ''));
  const [showNewAddress, setShowNewAddress] = useState(false);
  const [newAddress, setNewAddress] = useState({ receiverName: '', phone: '', address: '', isDefault: false });
  const [addressError, setAddressError] = useState('');

  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('COD');
  const [promoInput, setPromoInput] = useState('');
  const [promo, setPromo] = useState<Promotion | null>(null);
  const [promoError, setPromoError] = useState('');
  const [phase, setPhase] = useState<'idle' | 'submitting' | 'redirecting'>('idle');

  const lines = useMemo(
    () =>
    cart.
    map((ci) => {
      const book = books.find((b) => b.id === ci.bookId);
      return book ? { book, quantity: ci.quantity } : null;
    }).
    filter((l): l is NonNullable<typeof l> => l !== null),
    [cart, books]
  );

  const subtotal = lines.reduce((s, l) => s + l.book.salePrice * l.quantity, 0);
  const shippingFee = subtotal >= FREE_SHIP_THRESHOLD ? 0 : SHIPPING_FEE;
  const discount = promo ? Math.min(promo.discountAmount, subtotal) : 0;
  const total = Math.max(0, subtotal + shippingFee - discount);
  const earnedPoints = Math.floor(total / 10000);

  const applyPromo = () => {
    const found = promotions.find((p) => p.code === promoInput.trim().toUpperCase());
    if (!found) {
      setPromo(null);
      return setPromoError('Mã khuyến mãi không tồn tại.');
    }
    const start = parseVnDate(found.startDate);
    start.setHours(0, 0, 0, 0);
    if (TODAY < start || TODAY > parseVnDate(found.endDate)) {
      setPromo(null);
      return setPromoError(`Mã đã hết hạn hoặc chưa đến thời gian áp dụng (${found.startDate} – ${found.endDate}).`);
    }
    setPromoError('');
    setPromo(found);
  };

  const saveNewAddress = () => {
    const { receiverName, phone, address } = newAddress;
    if (!receiverName.trim() || !phone.trim() || !address.trim()) {
      return setAddressError('Vui lòng nhập đầy đủ tên, số điện thoại và địa chỉ.');
    }
    if (!/^0\d[\d\s]{8,11}$/.test(phone.trim())) {
      return setAddressError('Số điện thoại không hợp lệ.');
    }
    const id = Math.max(...addresses.map((a) => a.id)) + 1;
    const created: ShippingAddress = { id, receiverName, phone, address, isDefault: newAddress.isDefault };
    setAddresses((prev) => [
    ...(newAddress.isDefault ? prev.map((a) => ({ ...a, isDefault: false })) : prev),
    created]
    );
    setAddressId(String(id));
    setShowNewAddress(false);
    setNewAddress({ receiverName: '', phone: '', address: '', isDefault: false });
    setAddressError('');
  };

  const submit = () => {
    const selected = addresses.find((a) => String(a.id) === addressId);
    if (!selected) return setAddressError('Vui lòng chọn địa chỉ giao hàng.');
    setPhase('submitting');
    setTimeout(() => {
      if (paymentMethod === 'VNPAY') setPhase('redirecting');
      setTimeout(
        () => {
          const order = placeOrder({
            receiverName: selected.receiverName,
            phone: selected.phone,
            address: selected.address,
            paymentMethod,
            promotionCode: promo?.code ?? null,
            discount,
            shippingFee
          });
          navigate(`/orders?placed=${order.id}`);
        },
        paymentMethod === 'VNPAY' ? 1400 : 0
      );
    }, 700);
  };

  return {
    lines,
    addresses,
    addressId,
    setAddressId,
    showNewAddress,
    setShowNewAddress,
    newAddress,
    setNewAddress,
    addressError,
    saveNewAddress,
    paymentMethod,
    setPaymentMethod,
    promoInput,
    setPromoInput,
    promo,
    promoError,
    applyPromo,
    removePromo: () => {
      setPromo(null);
      setPromoInput('');
    },
    subtotal,
    shippingFee,
    discount,
    total,
    earnedPoints,
    phase,
    submit
  };
}