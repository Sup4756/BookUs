export type OrderStatus =
'Pending' |
'Processing' |
'Shipping' |
'Completed' |
'Cancelled';

export type PaymentMethod = 'VNPAY' | 'COD';

export type PaymentStatus = 'Pending' | 'Success' | 'Failed';

export type CartItem = {
  bookId: number;
  quantity: number;
};

export type OrderDetail = {
  bookId: number;
  title: string;
  unitPrice: number;
  quantity: number;
};

export type Order = {
  id: number;
  orderCode: string;
  customerName: string;
  phone: string;
  address: string;
  createdAt: string;
  status: OrderStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus;
  subtotal: number;
  shippingFee: number;
  discount: number;
  promotionCode: string | null;
  totalAmount: number;
  items: OrderDetail[];
};

export type ShippingAddress = {
  id: number;
  receiverName: string;
  phone: string;
  address: string;
  isDefault: boolean;
};

export type Promotion = {
  code: string;
  discountAmount: number;
  startDate: string;
  endDate: string;
  description: string;
};