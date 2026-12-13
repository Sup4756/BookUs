import React, { createContext, useCallback, useContext, useMemo, useState } from 'react';
import { books as initialBooks } from '../data/books';
import { orders as initialOrders } from '../data/orders';
import type { Book } from '../types/book';
import type { CartItem, Order, OrderStatus, PaymentMethod } from '../types/order';

type PlaceOrderInput = {
  receiverName: string;
  phone: string;
  address: string;
  paymentMethod: PaymentMethod;
  promotionCode: string | null;
  discount: number;
  shippingFee: number;
};

type StoreContextValue = {
  books: Book[];
  cart: CartItem[];
  orders: Order[];
  cartCount: number;
  addToCart: (bookId: number, quantity: number) => void;
  updateQuantity: (bookId: number, quantity: number) => void;
  removeFromCart: (bookId: number) => void;
  placeOrder: (input: PlaceOrderInput) => Order;
  updateOrderStatus: (orderId: number, status: OrderStatus) => void;
  saveBook: (book: Book) => void;
  toggleDeleteBook: (bookId: number) => void;
};

const StoreContext = createContext<StoreContextValue | null>(null);

export function StoreProvider({ children }: {children: React.ReactNode;}) {
  const [books, setBooks] = useState<Book[]>(initialBooks);
  const [cart, setCart] = useState<CartItem[]>([
  { bookId: 1, quantity: 1 },
  { bookId: 4, quantity: 2 }]
  );
  const [orders, setOrders] = useState<Order[]>(initialOrders);

  const stockOf = useCallback(
    (bookId: number) => books.find((b) => b.id === bookId)?.stockQuantity ?? 0,
    [books]
  );

  const addToCart = useCallback(
    (bookId: number, quantity: number) => {
      setCart((prev) => {
        const existing = prev.find((i) => i.bookId === bookId);
        const max = stockOf(bookId);
        if (max <= 0) return prev;
        if (existing) {
          return prev.map((i) =>
          i.bookId === bookId ? { ...i, quantity: Math.min(i.quantity + quantity, max) } : i
          );
        }
        return [...prev, { bookId, quantity: Math.min(quantity, max) }];
      });
    },
    [stockOf]
  );

  const updateQuantity = useCallback(
    (bookId: number, quantity: number) => {
      const max = stockOf(bookId);
      setCart((prev) =>
      prev.map((i) =>
      i.bookId === bookId ? { ...i, quantity: Math.max(1, Math.min(quantity, max)) } : i
      )
      );
    },
    [stockOf]
  );

  const removeFromCart = useCallback((bookId: number) => {
    setCart((prev) => prev.filter((i) => i.bookId !== bookId));
  }, []);

  const placeOrder = useCallback(
    (input: PlaceOrderInput): Order => {
      const items = cart.
      map((ci) => {
        const book = books.find((b) => b.id === ci.bookId);
        if (!book) return null;
        return { bookId: book.id, title: book.title, unitPrice: book.salePrice, quantity: ci.quantity };
      }).
      filter((x): x is NonNullable<typeof x> => x !== null);
      const subtotal = items.reduce((s, i) => s + i.unitPrice * i.quantity, 0);
      const nextId = Math.max(...orders.map((o) => o.id)) + 1;
      const order: Order = {
        id: nextId,
        orderCode: `DH20261002-${String(nextId).slice(-4)}`,
        customerName: input.receiverName,
        phone: input.phone,
        address: input.address,
        createdAt: '02/10/2026 10:30',
        status: 'Pending',
        paymentMethod: input.paymentMethod,
        paymentStatus: input.paymentMethod === 'VNPAY' ? 'Success' : 'Pending',
        subtotal,
        shippingFee: input.shippingFee,
        discount: input.discount,
        promotionCode: input.promotionCode,
        totalAmount: Math.max(0, subtotal + input.shippingFee - input.discount),
        items
      };
      setOrders((prev) => [order, ...prev]);
      setBooks((prev) =>
      prev.map((b) => {
        const line = items.find((i) => i.bookId === b.id);
        return line ? { ...b, stockQuantity: b.stockQuantity - line.quantity } : b;
      })
      );
      setCart([]);
      return order;
    },
    [books, cart, orders]
  );

  const updateOrderStatus = useCallback((orderId: number, status: OrderStatus) => {
    setOrders((prev) => {
      const target = prev.find((o) => o.id === orderId);
      if (target && status === 'Cancelled' && target.status !== 'Cancelled') {
        setBooks((bs) =>
        bs.map((b) => {
          const line = target.items.find((i) => i.bookId === b.id);
          return line ? { ...b, stockQuantity: b.stockQuantity + line.quantity } : b;
        })
        );
      }
      return prev.map((o) =>
      o.id === orderId ?
      {
        ...o,
        status,
        paymentStatus:
        status === 'Completed' && o.paymentMethod === 'COD' ? 'Success' : o.paymentStatus
      } :
      o
      );
    });
  }, []);

  const saveBook = useCallback((book: Book) => {
    setBooks((prev) =>
    prev.some((b) => b.id === book.id) ? prev.map((b) => b.id === book.id ? book : b) : [book, ...prev]
    );
  }, []);

  const toggleDeleteBook = useCallback((bookId: number) => {
    setBooks((prev) => prev.map((b) => b.id === bookId ? { ...b, isDeleted: !b.isDeleted } : b));
  }, []);

  const value = useMemo<StoreContextValue>(
    () => ({
      books,
      cart,
      orders,
      cartCount: cart.reduce((s, i) => s + i.quantity, 0),
      addToCart,
      updateQuantity,
      removeFromCart,
      placeOrder,
      updateOrderStatus,
      saveBook,
      toggleDeleteBook
    }),
    [books, cart, orders, addToCart, updateQuantity, removeFromCart, placeOrder, updateOrderStatus, saveBook, toggleDeleteBook]
  );

  return <StoreContext.Provider value={value}>{children}</StoreContext.Provider>;
}

export function useStore(): StoreContextValue {
  const ctx = useContext(StoreContext);
  if (!ctx) throw new Error('useStore must be used within StoreProvider');
  return ctx;
}