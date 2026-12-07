"use client";

import { renderAsync } from "docx-preview";
import { useEffect, useRef } from "react";

export default function DocxRenderer({
  blob,
  onError,
  onRendered,
}: {
  blob: Blob;
  onError?: (message: string) => void;
  /** Reports the untransformed A4 page width so the parent can compute fit-to-width. */
  onRendered?: (width: number, height: number, pageHeight: number) => void;
}) {
  const hostRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    let cancelled = false;
    let observer:ResizeObserver|undefined;
    host.innerHTML = "";

    void renderAsync(blob, host, host, {
      className: "docx-preview",
      inWrapper: false,
      breakPages: true,
      renderHeaders: true,
      renderFooters: true,
      ignoreWidth: false,
      ignoreHeight: false,
    })
      .then(() => {
        if (cancelled) return;
        const measure=()=>{
          const pages=Array.from(host.querySelectorAll<HTMLElement>("section"));
          const width=Math.max(...pages.map(page=>page.offsetWidth),host.scrollWidth);
          if(width>0)onRendered?.(width,host.scrollHeight,pages[0]?.offsetHeight??host.scrollHeight);
        };
        measure();observer=new ResizeObserver(measure);observer.observe(host);
      })
      .catch((error: unknown) => {
        if (!cancelled) {
          onError?.(error instanceof Error ? error.message : "Не удалось отобразить DOCX.");
        }
      });

    return () => {
      cancelled = true;
      observer?.disconnect();
    };
  }, [blob, onError, onRendered]);

  return <div ref={hostRef} className="docx-host" aria-label="Просмотр документа" />;
}
