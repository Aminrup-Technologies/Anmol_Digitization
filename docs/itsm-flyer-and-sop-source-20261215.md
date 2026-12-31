# ITSM communication source — flyers, user manual, and SOPs

| | |
| :--- | :--- |
| **Date** | 15 December 2026 |
| **What this is** | Plain-language source for flyers, a short user manual, and role SOPs. Drawn from the ITSM product as it behaves in Anmol Dristi. |
| **What this is not** | A certified release record, a deployment approval, or a decision on any open owner question. Do not treat it as a change to `docs/INDEX.md`. |

Upload this file to ChatGPT. Then ask it to produce **one piece at a time** from the section you name. Tell it to use only this file, to keep Anmol Industries language, and not to add screens, buttons, approval steps, or timings that are not written here.

Suggested first instruction:

> Use only the attached ITSM source. Write for Anmol Industries employees who are not IT developers. Short sentences. No employee names, no ticket numbers from testing, no email addresses, no server names. Produce the piece I name. If a fact is not in the source, leave it out.

Pieces you can ask for:

1. One flyer for the whole ITSM module.
2. One flyer each for Incident Request, Service Request, and Change Request.
3. A short user manual (all roles, 4–6 pages).
4. A one-page SOP for each role: Requester, IT Agent, Approver, Admin.
5. A short note for the other roles in section 10.

---

## 1. Words to use

| Say this | Not this |
| :--- | :--- |
| ITSM, inside Anmol Dristi | Ticketing engine, BLL, seed, DTO |
| Incident Request (IR) | Incident ticket type id |
| Service Request (SR) | |
| Change Request (CR) | |
| The person who raised it | Requester, only if the SOP needs the role name |
| IT agent | Assignee, actor, executor |
| Reporting manager | RM |
| IT Head | ItHead |
| Ticket Queue | Grid |
| Business hours | Wall-clock, unless you are explaining nights and weekends |
| On Hold, and why | Paused clock |

Ticket numbers look like `IR`, `SR`, or `CR`, then the year and month, then a sequence. Example shape only: `IR26080042`. Do not print a real ticket number on a flyer.

---

## 2. Whole module — flyer source

**One sentence.** ITSM is how Anmol raises, approves, and closes IT work inside Anmol Dristi.

**Who it is for.** Any employee who needs IT. The IT agent who does the work. The reporting manager or IT Head who must approve before some work starts. The admin who keeps the catalogues, the teams, and the clocks in order.

**Three kinds of request.**

- **Incident Request** — something is broken or work has stopped. It goes to IT without an approval step.
- **Service Request** — asking IT to provide something. The reporting manager approves first.
- **Change Request** — a change to a system. Only a Company-Wide IT Team member may raise one. The IT Head approves it. The IT Head cannot raise one.

**What the person does.** Choose the request type, the category path, how widely it hurts, and how fast it is needed. Write a title and what happened. Attach a file if it helps. Submit.

**What happens next.** ITSM gives the ticket a number, routes it to an IT agent or a support group, and shows it on the Ticket Queue. If approval is required, work waits until the named approver accepts it. The IT agent moves it through the work. The person who raised it confirms it is done.

**The path, in order.** Raised → Waiting for approval, only when approval applies → New → In Progress → Resolved → Closed. On Hold can sit between In Progress and the next step. Cancelled and Rejected stop the ticket.

**Two clocks, in business hours.** Closure is the time from assignment until the ticket is closed. Resolution is the time from when work started until it was marked resolved. Nights, weekends, and time on hold do not count as work time. The ticket page shows each clock as a dial, the time left, and the milestones along the way.

**Priority.** The person who raises the ticket does not pick P1, P2, P3, or P4. They pick Impact and Urgency. ITSM sets the priority from that pair. An IT agent may change it later, and must write the reason.

**Where to click.** ITSM menu: Ticket Queue, Create Ticket. Admins also see Approval Config, Category Config, Company IT Team, SLA Config, and Support Group Config.

**Flyer lines you may use.**

- Raise it once. Follow it until it is closed.
- Broken now? Raise an Incident.
- Need IT to do something? Raise a Service Request. Your manager approves it.
- Changing a system? Raise a Change Request. The IT Head approves it.
- You do not choose the priority. You say how wide the impact is, and how urgent it is.
- The person who raised it is the one who closes it.

**Do not put on the flyer.** Test mailboxes, server names, employee codes, the internal names of stored procedures, or any step that is listed in section 12.

---

## 3. Incident Request — flyer source

**Name.** Incident Request. Short name IR.

**Use it when.** A service is down, a device has failed, people cannot work, or something that used to work has stopped.

**Do not use it when.** The person wants a new service, an access change, or a planned change to a system. Those are a Service Request or a Change Request.

**Who can raise it.** An employee who can open Create Ticket. It is offered on the create screen.

**Approval.** None, in the standard setup. The ticket goes straight to IT.

**Who works it.** The IT agent ITSM assigns from the category, or an agent who takes an unassigned ticket.

**What good detail looks like.** What stopped, who is affected, which plant or office, what was tried, and a photo or a file if there is one.

**Path.** Raised → New → In Progress → Resolved → Closed. The person who raised it can cancel while it is still New. The IT agent can put it On Hold, mark it Resolved, or cancel it once work has started. The person who raised it closes it, or sends it back within 72 hours of resolution.

**Clock.** The incident should be picked up and worked inside the response and resolution windows for its priority. The page shows time left in business hours.

**Flyer lines.**

- If work has stopped, raise an Incident Request.
- No approval queue. IT takes it from here.
- Say the impact and the urgency. ITSM sets the priority.
- When IT says it is resolved, check it, then close it. If it is not fixed, send it back within 72 hours.

---

## 4. Service Request — flyer source

**Name.** Service Request. Short name SR.

**Use it when.** The person is asking IT to provide a service: access, a setup, a password task, equipment, or other work that is not “it is broken right now” and is not a system change.

**Who can raise it.** An employee who can open Create Ticket. It is offered on the create screen.

**Approval.** The reporting manager approves before IT starts, in the standard setup.

**Who that manager is.** The reporting manager already stored for that employee. The person does not pick a different approver on the form.

**If that manager cannot approve.** When the manager record is missing, inactive, in another company, or is the same person as the requester, the Service Request goes to the IT Head instead of the manager. Say this in the SOP, not as the headline of the flyer.

**A special case for the IT Head.** A Service Request raised by the Global IT Head is approved only by that person’s reporting manager. It cannot be raised if that manager is not a valid approver. The IT Head does not approve their own Service Request.

**Path.** Raised → Waiting for approval → New or In Progress after approval → In Progress → Resolved → Closed. A rejection stops it. The person who raised it can cancel while it is still waiting for approval or still New.

**Flyer lines.**

- Need IT to do something for you? Raise a Service Request.
- Your reporting manager approves it before IT starts.
- You will see it under My Tickets. Your manager will see it under Pending Approvals.
- After it is resolved, you close it.

---

## 5. Change Request — flyer source

**Name.** Change Request. Short name CR.

**Use it when.** Someone is asking for a change to a system, not a break-fix and not an ordinary service.

**Who can raise it.** An active member of the Company-Wide IT Team for that company. It is not on the create screen for everyone else.

**Who cannot raise it.** The Global IT Head. A person who is not an active member of that company IT team.

**Approval.** The IT Head. Not the reporting manager. Approval Config keeps a Change Request on the IT Head path.

**Path.** Raised → Waiting for the IT Head → New or In Progress after approval → the same work path as other tickets → the person who raised it closes it. A rejection stops it.

**Flyer lines.**

- A change to a system starts as a Change Request.
- Only the Company-Wide IT Team can raise one.
- The IT Head approves it before the work starts.
- The IT Head does not raise Change Requests.

**Additive conflict notice (2026-12-23), decision pending.** The lines above saying the Global IT Head cannot raise a Change Request stay as written and match the application today. On 2026-12-23 the requester stated in chat a baseline under which the IT HOD may raise a Change Request and the IT HOD's Reporting Manager approves it. See `docs/INDEX.md` conflict C-12. Hold those two lines from any published flyer or SOP until C-12 is decided and the application matches.

**Proposed replacement wording (drafted 2026-12-23), pending C-12 owner record. Do not publish yet.** Since commit `bcb2c63` the application on this branch lets the Global IT Head raise a Change Request, approved by their Reporting Manager. This was observed on `AnmolDristiDev` on 2026-12-23 and is not deployed to LIVE. The text above stays as written. Once C-12 carries an owner record and the change is live, use these lines in place of the ones named:

| Where | Current line | Proposed line |
| --- | --- | --- |
| §2 Change Request bullet | Only a Company-Wide IT Team member may raise one. The IT Head approves it. The IT Head cannot raise one. | Only a Company-Wide IT Team member or the Global IT Head may raise one. The IT Head approves it. When the IT Head raises one, their reporting manager approves it instead. |
| §5 Who can raise it | An active member of the Company-Wide IT Team for that company. | An active member of the Company-Wide IT Team for that company, or the Global IT Head. |
| §5 Who cannot raise it | The Global IT Head. A person who is not an active member of that company IT team. | A person who is not an active member of that company IT team and is not the Global IT Head. |
| §5 Approval | The IT Head. Not the reporting manager. | The IT Head. Not the reporting manager. Exception: a Change Request raised by the Global IT Head is approved only by that person's reporting manager, and it cannot be raised if that manager is missing, inactive, or in another company. |
| §5 Flyer line | The IT Head does not raise Change Requests. | If the IT Head raises one, their reporting manager approves it. |
| §7 If create is refused | … and it is always refused for the Global IT Head. | … A Change Request raised by the Global IT Head is refused when their reporting manager is missing, inactive, or in another company. |
| §9 Change Request | One approver, the IT Head. The reporting manager is not asked. | One approver, the IT Head. The reporting manager is not asked, except on the IT Head's own Change Request, where only the IT Head's reporting manager approves. |
| §10 Company IT Team | … It does not remove the IT Head's separate prohibition. The IT Head still cannot raise one. | … The Global IT Head may raise a Change Request without being on this list. |
| §11 Global IT Head | … Cannot raise a Change Request. … | … May raise a Change Request, which goes only to their own reporting manager, and only if that manager is valid. … |

---

## 6. Shared facts for every manual

**Create Ticket, six steps.**

1. Request type.
2. Parent category.
3. Category.
4. Sub-category, when the catalogue has one.
5. Impact and Urgency. Both are required. They set the priority.
6. Title, which ITSM suggests from the path and the person may edit. Description. Optional attachments, up to 20 MB each. Allowed files include PDF, Word, Excel, text, CSV, and common images.

The branch comes from the employee’s record. The person does not type a ticket number.

**Ticket Queue tabs.**

| Tab | What it lists |
| :--- | :--- |
| My Queue | Open tickets assigned to me |
| Unassigned | Open tickets with no IT agent yet |
| All Open | Open tickets I am allowed to see |
| My Tickets | Tickets I raised |
| Pending Approvals | Tickets waiting for my approval |

The list can be filtered by request type, and a column click sorts the tickets already on screen.

**Queue views and Branch filter (2026-12-31).** Each authorized view is a tab with its ticket count. All Open and Pending Approvals appear only when that person is allowed to see them. The Branch filter lists only branches that are enrolled and activated on Company Branches for that person's company.

**Queue filter lists (2026-12-31).** Request Type, Priority, and Branch can take more than one value. Select All checks every item in that list. Clear All leaves the list empty, which means All.

**Ticket page, what each person sees.** The number and the status. The title, request type, who raised it, who it is assigned to, the category path, the branch, impact and urgency, and when it was raised. Two clocks, Closure and Resolution, with the time left and the milestones. The actions that this person is allowed to take. A conversation. The mail queued for this ticket, as far as this person is allowed to see. The approval history, when there is one. The audit trail, newest first, with the employee code beside the name and the time since the step below.

**Statuses.**

| Status | Meaning |
| :--- | :--- |
| Pending Approval | Named approvers have not finished |
| New | Accepted, and not yet in progress |
| In Progress | An IT agent is working it |
| On Hold | Paused. The reason is Requester, Vendor, or Internal |
| Resolved | IT believes the work is done. Waiting for the person who raised it |
| Closed | The person who raised it has accepted it |
| Cancelled | Stopped before a normal close |
| Rejected | An approver refused it |

**Conversation.** Messages on the ticket. The person who raised it is on one side. IT agents are on the other. An IT agent may mark a note internal so the requester does not see it.

**Notices.** ITSM can queue an email when a ticket is created or assigned, when approval is requested, when it is approved, rejected, put on hold because IT is waiting on the requester, resolved, closed, reopened, or reassigned. The flyer may say “you are notified at the important steps.” Do not promise that a message is already in the inbox. A queued notice can still be waiting to be sent.

**Clocks, one more time.** Business hours only. Closure runs from assignment to close. Resolution runs from In Progress to Resolved. The dial is full and red when the window is used up. A finished ticket shows the business hours actually used.

---

## 7. SOP — person who raises the ticket

**You are this person when** you need IT to fix something, provide something, or, if you are on the Company IT team, change a system.

**Before you start.** Know which of the three request types fits. Collect the plant or office, what you expected, what happened, and a screenshot if you have one.

**Steps.**

1. Open ITSM → Create Ticket.
2. Choose Incident Request, Service Request, or Change Request. Change Request appears only if you are allowed to raise one.
3. Choose the parent category, the category, and the sub-category when it is offered.
4. Choose Impact. Choose Urgency. Do not look for a priority dropdown. ITSM sets P1 to P4 from those two answers.
5. Read the suggested title. Edit it so a stranger can tell what you need. Write the description. Attach a file if it helps.
6. Submit. Note the ticket number.
7. Follow it under Ticket Queue → My Tickets.
8. If IT asks a question, answer in the conversation. If the ticket is On Hold because IT is waiting on you, reply. That is what releases the wait.
9. When the status is Resolved, check the work. If it is done, choose Closed. If it is not done, choose Reopen and write why. Reopen is available for 72 hours after it was resolved. After that, close is the remaining choice.
10. You may cancel while the ticket is still Pending Approval or still New. Write the reason. You cannot cancel it once an IT agent has started work. The agent can.

**You do not.** Assign it to a colleague, override the priority, approve your own Service Request or Change Request, or close a ticket that is still in progress.

**If create is refused.** A Service Request raised by the IT Head needs a valid reporting manager in the same company. An Incident that has been configured to need a manager cannot be raised when that manager is not valid. A Change Request is refused for anyone who is not an active Company IT member, and it is always refused for the Global IT Head.

---

## 8. SOP — IT agent

**You are this person when** the ticket is assigned to you, or you take an unassigned ticket you are allowed to take. The role behind the work list is the IT agent.

**Where you work.** Ticket Queue → My Queue for tickets already yours. Unassigned for tickets nobody has taken. Open the ticket. The Actions panel shows only the moves you are allowed to make. Your name and employee code are shown as the person acting.

**Steps by status.**

1. **New, and it is yours.** Choose In Progress when you start. Choose On Hold if you must pause, and pick the reason: Requester, Vendor, or Internal. Choose Requester when you are waiting on the person who raised it. That person is told.
2. **Unassigned, and you may take it.** Use Take ownership. It becomes yours.
3. **In Progress.** Do the work. Write in the conversation. Use an internal note for remarks the requester should not see. When the work is done, choose Resolved and write the resolution summary. You may put it On Hold, or cancel it, with a reason.
4. **On Hold.** When the wait is over, choose In Progress. You may cancel it, with a reason.
5. **Resolved or Closed.** You do not close it. The person who raised it closes it. If they reopen it within 72 hours, it comes back to In Progress and you work it again.
6. **Pending Approval.** Do not start the work and do not reassign it as the assignee. Wait until approval finishes.

**Reassign.** Choose the IT agent, write why, and submit. The list shows the person’s name and employee code. A ticket that belongs to a support group offers that group’s members.

**Override priority.** Choose the new priority and write the ITGC reason. The reason is mandatory. Do this only when the impact and urgency pair produced the wrong priority.

**Reading the clocks.** Closure is assignment to close. Resolution is start of work to resolved. Red and “0 hours left” means the window is already used up. The milestones show Assigned or In Progress, Warning, Due, and Closed or Resolved. The audit trail shows who acted, their employee code, and how long since the previous step. A gap in hours is the one to notice.

**You do not.** Approve a request unless you are also the named approver. Close the ticket. Reopen it. That belongs to the person who raised it.

---

## 9. SOP — approver

**You are this person when** a ticket lists you by name on an approval row. Holding a manager job title is not enough. The row says Manager or IT Head.

**Where you work.** Ticket Queue → Pending Approvals. Open the ticket. Approve, or reject with a reason. The reason is mandatory for a rejection.

**Who approves what, in the standard setup.**

| Request | Approver |
| :--- | :--- |
| Incident Request | Nobody. It does not wait for approval |
| Service Request | The requester’s reporting manager |
| Change Request | The IT Head |

**Service Request exception.** If the reporting manager is missing, inactive, in another company, or is the requester, the IT Head approves that Service Request instead.

**IT Head’s own Service Request.** Only that IT Head’s reporting manager approves it. There is no IT Head row on it.

**Change Request.** One approver, the IT Head. The reporting manager is not asked.

**More than one approver.** Everyone named must accept. One acceptance does not start the work while another row is still waiting. The IT Head does not get to finish a ticket while a manager row is still pending. When the last approval is done, an assigned ticket becomes In Progress. An unassigned ticket becomes New.

**Rejection.** The ticket becomes Rejected. The person who raised it is told. Work does not start.

**You do not.** Reassign the ticket, resolve it, or close it from the approval action. Use the agent steps only when you are also the assigned IT agent, and only after approval has finished.

---

## 10. SOP — admin

**You are this person when** the ITSM menu shows the config pages. Each page checks its own permission. Seeing the menu is the practical test.

**Approval Config.** Turn manager approval and IT Head approval on or off for a request type. A Change Request is kept on the IT Head path. Saving it with manager approval switched on is corrected to IT Head approval. Set the IT Head here. This is the person who receives IT Head approval rows.

**Category Config.** Maintain the parent category, the category, and the sub-category that people see on Create Ticket. This catalogue also decides which IT agent or group a ticket is routed to. Hide a category that should not be offered.

**Company IT Team.** Add or remove the employees who may raise a Change Request for that company. Membership has to be active, and the employee has to be active in that same company. Removing someone here removes their ability to raise a Change Request. It does not remove the IT Head’s separate prohibition. The IT Head still cannot raise one.

**SLA Config.** Maintain the business-hours calendar, including the working days, the hours, and the holidays, and the response and resolution windows for each priority. Those windows are what the dials on the ticket count down. There is no view-only mode. Opening the page means you can change it.

**Support Group Config.** Maintain the groups, their members, and which categories a group covers. An unassigned ticket in a group can be taken by a member of that group. Reassignment of a group ticket stays inside the group.

**Additive HOD Team Leader handoff note (2026-12-31, working tree, uncommitted).** The Support Group Config lines above stay. A later chat request asked that when IT HOD reassigns a ticket to a Team Leader who has team members, that team can take ownership or reassign to the leader's team members. The working tree now does that: HOD may pick such a Team Leader; the ticket's working group becomes the leader's group; a team member may take ownership from the leader; reassignment then stays inside the leader's team. This note is not a signed SOP change and does not authorise a deployment.

**Additive branch mapping home-branch override note (2026-12-31, working tree, uncommitted).** The default remains that a branch mapping names an agent based in that branch. A later chat request asked for a case-by-case override: an admin who can save Support Agent Mapping may allow one branch mapping to name an agent based elsewhere, with a reason. Routing then uses that agent until the mapping is switched off. This note is not a signed SOP change and does not authorise a schema run or a deployment.

**Admin habits.** Change the catalogue and the clocks in these pages. Do not edit a live ticket’s status from a config page. Do not deactivate the IT Head while approvals still name that person, unless a replacement IT Head is already saved.

---

## 11. Other roles

**Someone who can view tickets but is not the agent or the approver.** They can open a ticket in their company when they have ticket view. They do not get the work actions, the approval buttons, or internal notes. The mail list shows a notice only when it was addressed to them.

**Support group member.** They can take ownership of an unassigned ticket in their group, and they can be offered when that ticket is reassigned. They are then the IT agent for that ticket and follow section 8.

**Global IT Head.** Approves Change Requests, and approves a Service Request when the requester’s manager is not a valid approver. Cannot raise a Change Request. A Service Request they raise goes only to their own reporting manager, and only if that manager is valid.

**Company-Wide IT Team member.** May raise a Change Request, and still follows the requester SOP. Membership does not by itself make them the approver or the assigned agent.

**Person named on a hold.** If the hold reason is Requester, the person who raised the ticket is the one who must answer. Vendor and Internal holds are for the IT agent’s own follow-up. They do not send that same “waiting on you” notice.

---

## 12. Do not invent these

Leave these off flyers and out of the SOPs. They are not settled operating steps.

- An automatic close of a resolved ticket that the requester never closed. That behaviour is an open question.
- A promise that email is already delivered. ITSM queues the notice. A shared mail worker sends it.
- A blank reporting manager, or an inactive IT Head, as a tested path the employee should rely on.
- Any second approval chain, any extra status, or a priority the requester types in by hand.
- Names, photos, or ticket numbers from UAT and local testing.
- The connection string, mailbox settings, or anything from Web.config.

---

## 13. Picture ideas, if the flyer needs them

Use simple shapes. No screenshots of a logged-in session unless Anmol supplies a clean one.

- Three cards: Incident, Service Request, Change Request. One line under each from sections 3, 4, and 5.
- A straight path of six labels: Raised, Approval when needed, New, In Progress, Resolved, Closed. A side branch labelled On Hold.
- Two dials labelled Closure and Resolution. A caption: business hours, not nights and weekends.
- Four people, labelled by job: You raise it. Your manager approves a Service Request. The IT Head approves a Change Request. An IT agent does the work. You close it.
