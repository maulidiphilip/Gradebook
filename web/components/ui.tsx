"use client";

// Building blocks used by every page.
import { createContext, useCallback, useContext, useEffect, useRef, useState } from "react";

export function PageHeader({ title, help, children }: {
  title: string; help: string; children?: React.ReactNode;
}) {
  return (
    <header className="page-header">
      <div>
        <h1>{title}</h1>
        <p>{help}</p>
      </div>
      {children && <div className="actions">{children}</div>}
    </header>
  );
}

export function Empty({ title, children }: { title: string; children?: React.ReactNode }) {
  return <div className="empty"><strong>{title}</strong><div>{children}</div></div>;
}

export const Loading = () => <div className="empty" role="status">Loading...</div>;

export function Progress({ done, total }: { done: number; total: number }) {
  const percent = total ? Math.round((done / total) * 100) : 0;
  return (
    <div className="progress">
      <div className="bar"><span style={{ width: `${percent}%` }} /></div>
      <small>{done} of {total}</small>
    </div>
  );
}

// A pop-up window. <dialog> handles focus and the Escape key for us.
export function Modal({ title, onClose, children }: {
  title: string; onClose: () => void; children: React.ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    if (!ref.current?.open) ref.current?.showModal();
  }, []);

  return (
    <dialog ref={ref} onClose={onClose}>
      <div className="modal-head">
        <h2>{title}</h2>
        <button type="button" className="btn ghost" onClick={onClose}>Close</button>
      </div>
      {children}
    </dialog>
  );
}

// "Toasts": short messages in the corner after you do something
type Toast = { id: number; text: string; bad: boolean };
const ToastContext = createContext<(text: string, bad?: boolean) => void>(() => {});
export const useToast = () => useContext(ToastContext);

export function ToastProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);
  const nextId = useRef(0);

  const show = useCallback((text: string, bad = false) => {
    const id = ++nextId.current;
    setToasts((all) => [...all, { id, text, bad }]);
    setTimeout(() => setToasts((all) => all.filter((t) => t.id !== id)), bad ? 8000 : 4000);
  }, []);

  return (
    <ToastContext.Provider value={show}>
      {children}
      <div className="toasts" aria-live="polite">
        {toasts.map((t) => <div key={t.id} className={t.bad ? "toast bad" : "toast"}>{t.text}</div>)}
      </div>
    </ToastContext.Provider>
  );
}
