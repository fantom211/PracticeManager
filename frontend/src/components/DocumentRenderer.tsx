"use client";

import { FileWarning, Maximize, ZoomIn, ZoomOut } from "lucide-react";
import dynamic from "next/dynamic";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { Alert, EmptyState } from "@/components/ui";
import { errorMessage, fetchBlob } from "@/lib/api";

const DocxRenderer=dynamic(()=>import("@/components/DocxRenderer"),{ssr:false,loading:()=> <div className="skeleton h-24 w-full"/>});
const PdfRenderer=dynamic(()=>import("@/components/PdfRenderer"),{ssr:false,loading:()=> <div className="skeleton h-24 w-full"/>});
type ZoomState={mode:"fit"|"page"}|{mode:"custom";value:number};
type Dimensions={width:number;height:number;pageHeight:number};

export interface DocumentRendererProps {
  previewUrl:string|null;
  fileName:string|null;
  version?:number|null;
  viewportClassName?:string;
  viewportTestId?:string;
}

export function DocumentRenderer({previewUrl,fileName,version,viewportClassName="",viewportTestId}:DocumentRendererProps) {
  const url=useMemo(()=>{
    if(!previewUrl||!version||previewUrl.includes("version="))return previewUrl;
    return `${previewUrl}${previewUrl.includes("?")?"&":"?"}version=${version}`;
  },[previewUrl,version]);
  return <DocumentRendererContent key={`${url}|${fileName}`} url={url} fileName={fileName} viewportClassName={viewportClassName} viewportTestId={viewportTestId}/>;
}

function DocumentRendererContent({url,fileName,viewportClassName,viewportTestId}:{url:string|null;fileName:string|null;viewportClassName:string;viewportTestId?:string}) {
  const [blob,setBlob]=useState<Blob|null>(null),[error,setError]=useState<string|null>(null),[loading,setLoading]=useState(!!url);
  const [natural,setNatural]=useState<Dimensions>({width:0,height:0,pageHeight:0});
  const [viewport,setViewport]=useState({width:0,height:0});
  const [zoom,setZoom]=useState<ZoomState>({mode:"page"});
  const viewportRef=useRef<HTMLDivElement>(null);
  useEffect(()=>{
    if(!url)return;
    let cancelled=false;
    void fetchBlob(url).then(result=>{if(!cancelled)setBlob(result);}).catch(error=>{if(!cancelled)setError(errorMessage(error));}).finally(()=>{if(!cancelled)setLoading(false);});
    return ()=>{cancelled=true;};
  },[url]);
  useEffect(()=>{
    const element=viewportRef.current;if(!element)return;
    const observer=new ResizeObserver(entries=>{const size=entries[0]?.contentRect;if(size)setViewport({width:size.width,height:size.height});});
    observer.observe(element);return ()=>observer.disconnect();
  },[]);
  const onRendered=useCallback((width:number,height:number,pageHeight:number)=>{
    setNatural(previous=>previous.width===width&&previous.height===height&&previous.pageHeight===pageHeight?previous:{width,height,pageHeight});
  },[]);
  const onError=useCallback((message:string)=>setError(message),[]);
  const fitWidth=natural.width&&viewport.width?viewport.width/natural.width:1;
  const fitPage=natural.pageHeight&&viewport.height?Math.min(fitWidth,viewport.height/natural.pageHeight):fitWidth;
  const scale=zoom.mode==="custom"?zoom.value:zoom.mode==="page"?fitPage:fitWidth;
  const isPdf=blob?.type==="application/pdf"||(fileName??"").toLowerCase().endsWith(".pdf");
  const changeZoom=(amount:number)=>setZoom({mode:"custom",value:Math.max(.1,Math.min(4,Number((scale+amount).toFixed(2))))});
  return <div className="document-renderer flex h-full min-h-0 w-full flex-col bg-white">
    <div ref={viewportRef} data-testid={viewportTestId??"document-renderer-viewport"} className={`min-h-0 flex-1 overflow-auto bg-slate-100 p-4 ${viewportClassName}`}>
      <div className="document-renderer-pages" style={{width:natural.width?Math.max(viewport.width,natural.width*scale):"100%",minHeight:"100%",display:"flex",flexDirection:"column",alignItems:"center"}}>
        {!url?<EmptyState icon={FileWarning} title="Предпросмотр недоступен" description="Файл документа ещё не загружен."/>:loading?<div className="skeleton h-[420px] w-full max-w-[820px]"/>:error?<Alert tone="error">{error}</Alert>:blob?isPdf?<PdfRenderer blob={blob} scale={scale} onRendered={onRendered} onError={onError}/>:<div className="document-docx-scaled" style={{position:"relative",width:natural.width?natural.width*scale:"100%",height:natural.height?natural.height*scale:undefined,flexShrink:0}}><div style={{position:natural.height?"absolute":"relative",left:0,top:0,width:natural.width||"100%",transform:`scale(${scale})`,transformOrigin:"top left"}}><DocxRenderer blob={blob} onRendered={onRendered} onError={onError}/></div></div>:null}
      </div>
    </div>
    <div className="flex shrink-0 flex-wrap items-center justify-center gap-2 border-t border-line bg-white px-3 py-3" role="group" aria-label="Масштаб документа">
      <button type="button" title="Страница целиком" aria-label="Страница целиком" className={`btn btn-sm ${zoom.mode==="page"?"btn-primary":"btn-secondary"}`} aria-pressed={zoom.mode==="page"} onClick={()=>setZoom({mode:"page"})}><Maximize size={15}/></button>
      <button type="button" className={`btn btn-sm ${zoom.mode==="fit"?"btn-primary":"btn-secondary"}`} aria-pressed={zoom.mode==="fit"} onClick={()=>setZoom({mode:"fit"})}>По ширине</button>
      <button type="button" className={`btn btn-sm ${zoom.mode==="custom"&&zoom.value===1?"btn-primary":"btn-secondary"}`} aria-pressed={zoom.mode==="custom"&&zoom.value===1} onClick={()=>setZoom({mode:"custom",value:1})}>100%</button>
      <button type="button" className="btn btn-secondary btn-sm" title="Уменьшить масштаб" aria-label="Уменьшить масштаб" onClick={()=>changeZoom(-.1)}><ZoomOut size={16}/></button>
      <span className="min-w-[42px] text-center text-[12px] tabular-nums text-muted">{Math.round(scale*100)}%</span>
      <button type="button" className="btn btn-secondary btn-sm" title="Увеличить масштаб" aria-label="Увеличить масштаб" onClick={()=>changeZoom(.1)}><ZoomIn size={16}/></button>
    </div>
  </div>;
}
