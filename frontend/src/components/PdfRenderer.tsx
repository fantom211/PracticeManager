"use client";

import { getDocument, GlobalWorkerOptions, type PDFPageProxy, type RenderTask } from "pdfjs-dist";
import { useEffect, useRef, useState } from "react";

GlobalWorkerOptions.workerSrc = new URL("pdfjs-dist/build/pdf.worker.min.mjs", import.meta.url).toString();

export default function PdfRenderer({blob,scale,onRendered,onError}:{blob:Blob;scale:number;onRendered:(width:number,height:number,pageHeight:number)=>void;onError:(message:string)=>void}) {
  const [pages,setPages]=useState<PDFPageProxy[]>([]);
  useEffect(()=>{
    let cancelled=false;
    const task=blob.arrayBuffer().then(data=>{
      if(cancelled)return null;
      return getDocument({data:new Uint8Array(data)});
    });
    void task.then(async loading=>{
      if(!loading)return;
      const pdf=await loading.promise;
      const result:PDFPageProxy[]=[];
      for(let number=1;number<=pdf.numPages;number++) {
        if(cancelled)return;
        result.push(await pdf.getPage(number));
      }
      if(cancelled)return;
      const viewports=result.map(page=>page.getViewport({scale:1}));
      onRendered(Math.max(...viewports.map(v=>v.width)),viewports.reduce((sum,v)=>sum+v.height,0),viewports[0]?.height??0);
      setPages(result);
    }).catch(error=>{if(!cancelled)onError(error instanceof Error?error.message:"Не удалось отобразить PDF.");});
    return ()=>{cancelled=true;void task.then(loading=>loading?.destroy()).catch(()=>undefined);};
  },[blob,onRendered,onError]);
  return <div className="flex w-max flex-col items-center gap-4" aria-label="Просмотр PDF">{pages.map(page=><PdfPage key={page.pageNumber} page={page} scale={scale} onError={onError}/>)}</div>;
}

function PdfPage({page,scale,onError}:{page:PDFPageProxy;scale:number;onError:(message:string)=>void}) {
  const host=useRef<HTMLDivElement>(null);
  const viewport=page.getViewport({scale});
  useEffect(()=>{
    const element=host.current;
    if(!element)return;
    const ratio=Math.min(window.devicePixelRatio||1,2);
    const viewport=page.getViewport({scale:scale*ratio});
    const canvas=document.createElement("canvas");
    canvas.width=Math.ceil(viewport.width);canvas.height=Math.ceil(viewport.height);
    canvas.style.width=`${viewport.width/ratio}px`;canvas.style.height=`${viewport.height/ratio}px`;
    canvas.setAttribute("role","img");canvas.setAttribute("aria-label",`Страница ${page.pageNumber}`);
    element.replaceChildren(canvas);
    const context=canvas.getContext("2d");
    if(!context){onError("Браузер не поддерживает отрисовку PDF.");return;}
    let task:RenderTask|undefined,cancelled=false;
    try{task=page.render({canvas,canvasContext:context,viewport});void task.promise.catch(error=>{if(!cancelled)onError(error instanceof Error?error.message:"Ошибка отображения страницы.");});}
    catch(error){onError((error as Error).message);}
    return ()=>{cancelled=true;task?.cancel();canvas.remove();};
  },[page,scale,onError]);
  return <div ref={host} className="shrink-0 bg-white shadow-sm" style={{width:viewport.width,height:viewport.height}}/>;
}
