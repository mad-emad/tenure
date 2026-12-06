# Announcements and praise

This chapter specifies announcements (posts by Admins to an audience, with comments that have one level of replies, likes and mentions) and praise (public recognition from one colleague to another). Implementers of the feed, comments, likes, mentions and praise read it in full.

It relies on [cross-cutting.md](cross-cutting.md) for lists, deletion, attachments and user-written text (X-80 to X-83), and on [notifications.md](notifications.md) for the notifications these actions produce.

## Announcements

### What it is for

Admins tell people things: a new policy, an office closure, a welcome. Each announcement goes to everyone or to chosen companies, departments or people; anyone who can see it can comment, reply, like and mention colleagues.

Out of scope, deliberately: posting by non-Admins, pinning, scheduling, expiry, email delivery, read receipts and rich text.

### Entities (in plain words; the schema is in [03-data-model.md](../03-data-model.md))

- **Announcement**: title, body, files, author, audience (a scope and a list of IDs), creation and last-edit instants.
- **Comment**: on one announcement; either a top-level comment or a reply to a top-level comment; body, files, author.
- **Like**: one person's like on one announcement or one comment.
- **Mention**: a person named in an announcement or comment body (X-83).

### Posting and audience

| ID | Requirement |
|---|---|
| ANN-01 | Only Admins post announcements. |
| ANN-02 | An announcement has a title (1–200 characters), a body (1–5,000 characters, plain text with mention tokens, X-81, X-83), 0 to 5 files (X-60, X-61) and an audience. |
| ANN-03 | The audience is a scope, one of `Everyone`, `Company`, `Department`, `Employees`, and, for every scope except `Everyone`, a non-empty list of IDs of that kind belonging to the organization. "Everyone" is a value of the scope, never an empty or missing list. A company or department listed in an audience cannot be deleted ([organization.md](organization.md) ORG-12, ORG-23); the Admin edits the audience first. |
| ANN-04 | Who can see an announcement is worked out **when it is read**, from the reader's current company, department and identity: `Everyone` → every signed-in employee; `Company` → the reader's current company is in the list; `Department` → the reader's current department is in the list; `Employees` → the reader is in the list. The author and every Admin always see every announcement. No list of readers is ever stored, so a person who joins a department later sees its earlier announcements, and a person who leaves it stops seeing them. |
| ANN-05 | Removed. A company or department in an audience cannot be deleted (ANN-03), so no audience is ever rewritten. |
| ANN-06 | Publishing notifies every person in the audience at that moment, except the author ([notifications.md](notifications.md)). Editing does not notify anyone again, except newly mentioned people (ANN-21). |
| ANN-07 | The **author** edits their announcement: title, body, files and audience. An edited announcement shows "Edited" with the last-edit instant. Nobody else edits it, Admins included. |
| ANN-08 | The **author or any Admin** deletes an announcement. Deleting removes its comments, replies, likes, mentions and files. |
| ANN-09 | The feed lists the announcements the reader can see, newest first, 10 per page (X-25), searchable by title and body. Each item shows the author, the instant, the like count, whether the reader liked it, and the comment count. |

### Comments, replies and likes

| ID | Requirement |
|---|---|
| ANN-10 | Anyone who can see an announcement may comment on it. A comment has a body (1–2,000 characters, plain text with mention tokens) and 0 to 3 files. |
| ANN-11 | Replies go one level deep: a reply names a top-level comment of the same announcement as its parent. A reply whose parent is itself a reply, or a comment of another announcement, is refused (400). The interface's "Reply" on a reply creates a reply to the same top-level comment. |
| ANN-12 | The **comment's author** edits a comment (shown "Edited"). The **comment's author or any Admin** deletes it. Deleting a top-level comment deletes its replies. |
| ANN-13 | Anyone who can see an announcement may like it and like any of its comments, once each (unique per person and announcement, and per person and comment). Liking again removes the like. Anyone who can see the announcement can see who liked it. |
| ANN-14 | Comments are listed oldest first under their announcement, with replies oldest first under their parent; comments are paged 20 per page. |

### Mentions

| ID | Requirement |
|---|---|
| ANN-20 | An announcement or comment may mention people with the token of X-83. Only people who can see the announcement (ANN-04) may be mentioned; the mention picker offers only them, and the server refuses a save that mentions anyone else (400). |
| ANN-21 | Each mentioned person is notified once per announcement or comment: on creation, and on an edit only if they were not mentioned before. Mentioning oneself does not notify. |

### Edge cases

| Case | Expected result |
|---|---|
| An Employee calls the create endpoint | 403. |
| An Admin who is not the author edits an announcement | 403; they may delete it. |
| Scope `Department` with an empty list | Validation error on the audience. |
| An audience ID from another organization | Validation error (the ID does not exist for this organization). |
| A person moves from Sales to Support | They stop seeing Sales announcements and start seeing Support announcements, including older ones. |
| A reply to a reply | 400 (ANN-11). |
| Two clicks on Like at once | One like exists (unique index; the second request returns the current state). |

### What a demo visitor must see working

A feed with announcements to everyone, to one department and to one company; as the HR Admin, posting to a department and editing it; as the contributor, commenting, replying, liking and mentioning the team lead, who then sees the mention in their notifications; the contributor not seeing an announcement addressed to another department.

## Praise

### What it is for

Any colleague can publicly recognize another with a badge and a short message. Praise appears on the recipient's profile for everyone to see.

### Entities

- **Praise**: giver, recipient, badge, message, instant.

| ID | Requirement |
|---|---|
| PRS-01 | Anyone signed in may give praise to another employee of the organization whose employment has not ended. Praising oneself is refused (400), and the database also forbids giver = recipient. |
| PRS-02 | Praise has a badge and a message (1–500 characters, plain text). The badge is one of nine named values: `TopPerformer`, `LeadershipImpact`, `CustomerHero`, `AboveAndBeyond`, `HighFive`, `LeavingALegacy`, `TeamPlayer`, `RockstarRookie`, `RisingStar` (labels Top Performer, Leadership Impact, Customer Hero, Above & Beyond, High Five, Leaving a Legacy, Team Player, Rockstar Rookie, Rising Star). |
| PRS-03 | Praise is visible to everyone signed in: on the recipient's profile (newest first, 10 per page) with the giver, badge, message and date. |
| PRS-04 | Praise cannot be edited. It can be removed by its **giver** or by **any Admin**. |
| PRS-05 | Giving praise notifies the recipient ([notifications.md](notifications.md)). |
| PRS-06 | Nothing limits how often one person praises another. |
| PRS-07 | The Praise page lists all praise of the organization, newest first, 10 per page (X-25), visible to anyone signed in, with giver, recipient, badge, message and date. |

### Edge cases

| Case | Expected result |
|---|---|
| Praise yourself | 400 "You cannot praise yourself." |
| A badge value that is not one of the nine | Validation error. |
| The recipient tries to remove praise they received | 403 (only the giver or an Admin). |

### What a demo visitor must see working

Seeded praise on several profiles; as the contributor, giving the team lead a "Team Player" badge, which the team lead sees in their notifications and on their profile; as the HR Admin, removing a praise.
