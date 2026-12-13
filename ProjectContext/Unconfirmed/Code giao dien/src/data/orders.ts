import type { Order, Promotion, ShippingAddress } from '../types/order';

export const shippingAddresses: ShippingAddress[] = [
{
  id: 1,
  receiverName: 'Nguyễn Văn Thái',
  phone: '0901 234 567',
  address: '12 Nguyễn Văn Bảo, P.4, Q. Gò Vấp, TP.HCM',
  isDefault: true
},
{
  id: 2,
  receiverName: 'Nguyễn Văn Thái',
  phone: '0901 234 567',
  address: '45 Lê Lợi, P. Bến Nghé, Q.1, TP.HCM (Công ty)',
  isDefault: false
}];


export const promotions: Promotion[] = [
{
  code: 'FAHASA20',
  discountAmount: 20000,
  startDate: '01/10/2026',
  endDate: '31/10/2026',
  description: 'Giảm 20.000đ cho đơn từ 150.000đ'
},
{
  code: 'SUMMER50',
  discountAmount: 50000,
  startDate: '01/06/2026',
  endDate: '31/08/2026',
  description: 'Đã hết hạn'
}];


export const orders: Order[] = [
{
  id: 10016,
  orderCode: 'DH20260926-0016',
  customerName: 'Nguyễn Văn Thái',
  phone: '0901 234 567',
  address: '12 Nguyễn Văn Bảo, P.4, Q. Gò Vấp, TP.HCM',
  createdAt: '26/09/2026 19:22',
  status: 'Shipping',
  paymentMethod: 'VNPAY',
  paymentStatus: 'Success',
  subtotal: 272000,
  shippingFee: 0,
  discount: 0,
  promotionCode: null,
  totalAmount: 272000,
  items: [{ bookId: 6, title: 'Clean Code', unitPrice: 272000, quantity: 1 }]
},
{
  id: 10012,
  orderCode: 'DH20260915-0012',
  customerName: 'Nguyễn Văn Thái',
  phone: '0901 234 567',
  address: '12 Nguyễn Văn Bảo, P.4, Q. Gò Vấp, TP.HCM',
  createdAt: '15/09/2026 08:47',
  status: 'Completed',
  paymentMethod: 'COD',
  paymentStatus: 'Success',
  subtotal: 212000,
  shippingFee: 20000,
  discount: 0,
  promotionCode: null,
  totalAmount: 232000,
  items: [
  { bookId: 1, title: 'Cho tôi xin một vé đi tuổi thơ', unitPrice: 76000, quantity: 1 },
  { bookId: 3, title: 'Đắc nhân tâm', unitPrice: 88000, quantity: 1 },
  { bookId: 7, title: 'Dế Mèn phiêu lưu ký', unitPrice: 48000, quantity: 1 }]

},
{
  id: 10021,
  orderCode: 'DH20261002-0021',
  customerName: 'Trần Thị Mai',
  phone: '0912 555 888',
  address: '88 Võ Văn Tần, Q.3, TP.HCM',
  createdAt: '02/10/2026 09:14',
  status: 'Pending',
  paymentMethod: 'COD',
  paymentStatus: 'Pending',
  subtotal: 164000,
  shippingFee: 20000,
  discount: 0,
  promotionCode: null,
  totalAmount: 184000,
  items: [
  { bookId: 1, title: 'Cho tôi xin một vé đi tuổi thơ', unitPrice: 76000, quantity: 1 },
  { bookId: 3, title: 'Đắc nhân tâm', unitPrice: 88000, quantity: 1 }]

},
{
  id: 10020,
  orderCode: 'DH20261001-0020',
  customerName: 'Lê Quốc Huy',
  phone: '0987 222 111',
  address: '23 Phan Đăng Lưu, Q. Bình Thạnh, TP.HCM',
  createdAt: '01/10/2026 20:41',
  status: 'Processing',
  paymentMethod: 'VNPAY',
  paymentStatus: 'Success',
  subtotal: 272000,
  shippingFee: 0,
  discount: 20000,
  promotionCode: 'FAHASA20',
  totalAmount: 252000,
  items: [{ bookId: 6, title: 'Clean Code', unitPrice: 272000, quantity: 1 }]
},
{
  id: 10019,
  orderCode: 'DH20260930-0019',
  customerName: 'Phạm Ngọc Hân',
  phone: '0933 444 777',
  address: '5 Trần Hưng Đạo, Q.5, TP.HCM',
  createdAt: '30/09/2026 15:02',
  status: 'Shipping',
  paymentMethod: 'COD',
  paymentStatus: 'Pending',
  subtotal: 302000,
  shippingFee: 20000,
  discount: 0,
  promotionCode: null,
  totalAmount: 322000,
  items: [{ bookId: 4, title: 'Tâm lý học về tiền', unitPrice: 151000, quantity: 2 }]
},
{
  id: 10018,
  orderCode: 'DH20260928-0018',
  customerName: 'Võ Minh Tuấn',
  phone: '0905 111 999',
  address: '102 Hai Bà Trưng, Q.1, TP.HCM',
  createdAt: '28/09/2026 11:30',
  status: 'Completed',
  paymentMethod: 'VNPAY',
  paymentStatus: 'Success',
  subtotal: 96000,
  shippingFee: 20000,
  discount: 0,
  promotionCode: null,
  totalAmount: 116000,
  items: [{ bookId: 7, title: 'Dế Mèn phiêu lưu ký', unitPrice: 48000, quantity: 2 }]
},
{
  id: 10017,
  orderCode: 'DH20260927-0017',
  customerName: 'Đặng Thu Hà',
  phone: '0977 000 333',
  address: '9 Nguyễn Trãi, Q.5, TP.HCM',
  createdAt: '27/09/2026 08:05',
  status: 'Cancelled',
  paymentMethod: 'VNPAY',
  paymentStatus: 'Failed',
  subtotal: 145000,
  shippingFee: 20000,
  discount: 0,
  promotionCode: null,
  totalAmount: 165000,
  items: [{ bookId: 5, title: 'Rừng Na Uy', unitPrice: 145000, quantity: 1 }]
}];