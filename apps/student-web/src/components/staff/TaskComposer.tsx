"use client";

import { useCallback, useState, type FormEvent } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { Check, Plus, Search } from "lucide-react";
import { staffWrite } from "@/lib/staff/client";
import { useToast } from "@/components/ToastProvider";
import { groupName, useWorkspace } from "./PracticeWorkspace";
import { Modal, StaffState } from "./StaffUI";

export function CreateTaskButton({ participantId }: { participantId?: string }) {
  const [open,setOpen]=useState(false);
  return <><button className="btn btn-primary" onClick={()=>setOpen(true)}><Plus size={16}/>Создать задание</button>{open&&<TaskComposer participantId={participantId} onClose={()=>setOpen(false)}/>}</>;
}

function TaskComposer({participantId,onClose}:{participantId?:string;onClose:()=>void}) {
  const workspace=useWorkspace(),cache=useQueryClient(),{notify}=useToast();
  const [title,setTitle]=useState(""),[description,setDescription]=useState(""),[deadline,setDeadline]=useState("");
  const [mode,setMode]=useState<"groups"|"students"|"practice">(participantId?"students":"groups");
  const [groups,setGroups]=useState<string[]>([]),[people,setPeople]=useState<string[]>(participantId?[participantId]:[]);
  const [stageId,setStageId]=useState(""),[search,setSearch]=useState("");
  const [error,setError]=useState(""),[busy,setBusy]=useState(false);
  const close=useCallback(()=>{if(!busy)onClose();},[busy,onClose]);
  const data=workspace.data;
  const candidates=data?.participants.filter(p=>!stageId||data.stages.some(s=>s.id===stageId&&s.practiceId===p.practiceId))??[];
  const allowedGroups=Array.from(new Set(candidates.map(p=>String(p.groupId))));
  const recipients=candidates.filter(p=>mode==="practice"?!!stageId:mode==="groups"?groups.includes(String(p.groupId)):people.includes(p.id));
  const filtered=candidates.filter(p=>String(p.studentName).toLocaleLowerCase().includes(search.toLocaleLowerCase())).sort((a,b)=>String(a.studentName).localeCompare(String(b.studentName),"ru"));
  const toggle=(ids:string[],id:string)=>ids.includes(id)?ids.filter(value=>value!==id):[...ids,id];
  async function submit(event:FormEvent) {
    event.preventDefault();setError("");setBusy(true);
    try {
      const result=await staffWrite<{created:number}>("task-assignments",{title,description,deadline,mode,stageId:stageId||null,groupIds:mode==="groups"?groups:[],participantIds:mode==="students"?people:[]});
      await cache.invalidateQueries({queryKey:["staff"]});notify(`Создано назначений: ${result.created}.`,"success");onClose();
    }catch(error){setError((error as Error).message);}finally{setBusy(false);}
  }
  return <Modal title="Создать задание" onClose={close}><form onSubmit={submit}>
    <div className="task-composer-body">
      <label className="staff-field">Название задания<input className="input" required maxLength={250} value={title} onChange={e=>setTitle(e.target.value)}/></label>
      <fieldset className="task-targets"><legend>Кому выдано</legend><div className="staff-segment">{([["groups","Группам"],["students","Студентам"],["practice","Всей практике"]] as const).map(([value,label])=><label className={mode===value?"selected":""} key={value}><input className="sr-only" type="radio" name="task-recipients" value={value} checked={mode===value} onChange={()=>{setMode(value);setError("");}}/>{label}</label>)}</div></fieldset>
      <StaffState loading={workspace.isPending} error={workspace.error}/>
      {data&&<>
        <label className="staff-field">Практика<select className="input" aria-label="Практика для задания" required={mode==="practice"} value={stageId} onChange={e=>{setStageId(e.target.value);setGroups([]);setPeople([]);}}><option value="">{mode==="practice"?"Выберите практику":"Все мои практики"}</option>{data.stages.filter(s=>s.status!=="completed"&&!s.isArchived).map(s=><option value={s.id} key={s.id}>{String(s.code)} · {String(data.practices.find(p=>p.id===s.practiceId)?.name)} · {groupName(data,data.practices.find(p=>p.id===s.practiceId)?.groupId)}</option>)}</select></label>
        {mode==="groups"&&<div className="task-recipient-list" role="group" aria-label="Группы получателей">{allowedGroups.map(id=><label key={id}><input type="checkbox" checked={groups.includes(id)} onChange={()=>setGroups(ids=>toggle(ids,id))}/><span>{groupName(data,id)}</span><span className="text-[12px] text-muted">{new Set(candidates.filter(p=>p.groupId===id).map(p=>p.studentId)).size} чел.</span></label>)}{!allowedGroups.length&&<p className="p-3 text-[13px] text-muted">Нет доступных групп.</p>}</div>}
        {mode==="students"&&<><label className="staff-search task-recipient-search"><Search size={16}/><input aria-label="Поиск студента по ФИО" placeholder="Поиск студента по ФИО" value={search} onChange={e=>setSearch(e.target.value)}/></label><div className="task-recipient-list" role="group" aria-label="Студенты получатели">{filtered.map(p=><label key={p.id}><input type="checkbox" checked={people.includes(p.id)} onChange={()=>setPeople(ids=>toggle(ids,p.id))}/><span><strong className="block font-medium">{String(p.studentName)}</strong><span className="text-[12px] text-muted">{groupName(data,p.groupId)} · {String(data.practices.find(practice=>practice.id===p.practiceId)?.name)}</span></span></label>)}{!filtered.length&&<p className="p-3 text-[13px] text-muted">Студенты не найдены.</p>}</div></>}
        <p className="text-[12px] text-muted" role="status">Студентов: {new Set(recipients.map(p=>p.studentId)).size} · назначений: {recipients.length}</p>
      </>}
      <label className="staff-field">Содержание задания<textarea className="input" rows={3} value={description} onChange={e=>setDescription(e.target.value)}/></label>
      <label className="staff-field">Срок сдачи<input className="input" type="date" required value={deadline} onChange={e=>setDeadline(e.target.value)}/></label>
      {error&&<p className="text-[13px] text-danger" role="alert">{error}</p>}
    </div><div className="staff-modal-footer"><button type="button" className="btn btn-secondary" onClick={onClose} disabled={busy}>Отмена</button><button className="btn btn-primary" disabled={busy||!recipients.length||!title.trim()||!deadline||workspace.isPending}><Check size={16}/>{busy?"Создание…":"Создать задание"}</button></div>
  </form></Modal>;
}
