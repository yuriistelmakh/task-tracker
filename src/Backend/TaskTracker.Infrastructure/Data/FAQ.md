# TaskTracker FAQ - AI Chatbot Knowledge Base

## Table of Contents
1. [Application Overview](#application-overview)
2. [Getting Started](#getting-started)
3. [Boards](#boards)
4. [Columns](#columns)
5. [Tasks](#tasks)
6. [User Roles & Permissions](#user-roles--permissions)
7. [Board Members](#board-members)
8. [Board Settings](#board-settings)
9. [Archiving](#archiving)
10. [Attachments](#attachments)
11. [Comments](#comments)
12. [Drag & Drop](#drag--drop)
13. [Search & Navigation](#search--navigation)
14. [User Profile](#user-profile)
15. [Notifications](#notifications)

---

## Application Overview

### What is TaskTracker?
TaskTracker is a collaborative task management application built with Blazor Server and ASP.NET Core. It follows a Kanban-style workflow where tasks move through columns on boards.

### Architecture
- **Frontend**: Blazor Interactive Server (.NET 9)
- **Backend**: ASP.NET Core Web API (.NET 9)
- **Database**: SQL Server
- **Real-time**: SignalR for live updates
- **File Storage**: Azure Blob Storage
- **Message Queue**: Azure Service Bus (for archiving)
- **Archiver**: Azure Functions (background processing)

### Key Technologies
- MudBlazor UI framework
- Refit for HTTP clients
- MediatR for CQRS pattern
- JWT authentication

---

## Getting Started

### How do I sign up?
1. Navigate to `/signup` page
2. Enter your display name, email, and password
3. Create a unique tag (username) starting with `@`
4. Click "Sign up"

### How do I log in?
1. Go to `/login` page
2. Enter your tag (e.g., `@username`) or email
3. Enter your password
4. Click "Log in"

### What happens after login?
You'll be redirected to the Home page (`/`) where you can see all your boards or create a new one.

---

## Boards

### What is a board?
A board is a workspace for organizing tasks. Each board contains columns (like "To Do", "In Progress", "Done") and tasks move between these columns.

### How do I create a board?
1. Click "Create a board" button on Home page
2. Enter board title (required, max 50 characters)
3. Optionally add description (max 500 characters)
4. Choose background color from predefined options
5. Click "Create"

### Board properties
- **Title**: Board name (editable by Admin/Owner)
- **Description**: Optional text description
- **Background Color**: Visual customization
- **Columns**: Vertical lanes for task organization
- **Members**: Users with access to the board
- **Archive Status**: Active or Archived

### How do I access a board?
Click on any board card from the Home page to open the board view.

### What can I see on a board?
- Board title and description
- All columns with their tasks
- Board members (avatars in header)
- Archive button (Admin/Owner only)
- Settings button (Admin/Owner only)

---

## Columns

### What is a column?
A column represents a stage in your workflow (e.g., "Backlog", "In Progress", "Testing", "Done"). Tasks move through columns as work progresses.

### How do I create a column?
1. Open a board
2. Click the "+" button after existing columns
3. Enter column title
4. Press Enter or click "Add"

### Can I rename a column?
Yes, if you're Admin or Owner:
1. Click the pencil icon next to the column title
2. Edit the name
3. Press Enter or click outside to save

### Can I delete a column?
Yes, if you're Admin or Owner:
1. Click the trash icon next to the column title
2. Confirm deletion
3. **Warning**: All tasks in the column will be deleted!

### Can I reorder columns?
Yes, drag and drop column headers to reorder them (Admin/Owner only).

---

## Tasks

### What is a task?
A task represents a unit of work to be completed. Tasks belong to columns and move through the workflow.

### How do I create a task?
1. Open a board
2. Click "Add task" in any column
3. Enter task title
4. Press Enter or click "Add"

### Task properties
- **Title**: Task name (required)
- **Description**: Detailed text with markdown support
- **Status**: Current column (workflow stage)
- **Priority**: Low, Medium, High, Critical
- **Assignee**: Team member responsible
- **Due Date**: Optional deadline
- **Attachments**: Files uploaded to the task
- **Comments**: Discussion thread

### How do I edit a task?
1. Click on a task card to open the Task Dialog
2. Edit any field:
   - Click title to edit inline
   - Click description to edit
   - Select assignee from dropdown
   - Set priority using color-coded buttons
   - Pick due date from calendar
   - Add attachments
   - Write comments

### How do I move a task?
**Method 1: Drag & Drop**
- Drag task card to another column

**Method 2: Task Dialog**
- Open task
- Select new status from dropdown

### How do I delete a task?
1. Open the task
2. Click the trash icon
3. Confirm deletion

### Can I reorder tasks within a column?
Yes, drag and drop tasks to reorder them within the same column.

---

## User Roles & Permissions

### What roles exist?
1. **Owner**: Full control (assigned at board creation)
2. **Admin**: Can manage board settings and members
3. **Member**: Can create/edit tasks, add comments
4. **Visitor**: Read-only access

### Owner permissions
- All Admin permissions
- Delete board
- Archive/Unarchive board
- Transfer ownership
- Cannot be kicked from board

### Admin permissions
- All Member permissions
- Change board settings (title, description, color)
- Add/remove members (except Owner)
- Change member roles (except Owner)
- Manage columns (create, rename, delete, reorder)

### Member permissions
- View board
- Create tasks
- Edit any task
- Move tasks between columns
- Add/delete attachments
- Add comments
- Assign tasks to members

### Visitor permissions
- View board
- View tasks (read-only)
- Cannot edit anything

### Can roles be changed?
Yes, Admins and Owners can change roles in Board Settings → Members tab.

---

## Board Members

### How do I add members?
1. Open Board Settings
2. Go to "Members" tab
3. Click "Invite a user"
4. Search by display name or tag
5. Select user from autocomplete
6. Choose role (Admin, Member, or Visitor)
7. Click "Send invitation"

### How do I view all members?
Click the avatars in the board header to see a quick list, or click "Show all" for the full member list dialog.

### How do I remove a member?
1. Open Board Settings → Members tab
2. Find the member
3. Click the trash icon
4. Confirm removal

**Note**: Only Admins can remove members (except Owner).

### How do I change a member's role?
1. Open Board Settings → Members tab
2. Select new role from dropdown next to member's name
3. Role updates immediately

### Can I see online members?
Yes, online members have a blue border around their avatar in the board header.

---

## Board Settings

### How do I access board settings?
Click the settings gear icon in the board header (visible to Admins and Owners only).

### General tab
- **Board title**: Edit board name
- **Board description**: Edit or add description
- **Delete board**: Permanently delete (Owner only)

### Appearance tab
- **Background color**: Choose from predefined color palette
- Colors are applied immediately to board cards

### Members tab
- **Member list**: View all board members with roles
- **Invite users**: Add new members with role selection
- **Role management**: Change member roles
- **Remove members**: Kick members from board
- **Statistics**: View counts by role (Owners, Admins, Members, Visitors)

---

## Archiving

### What is archiving?
Archiving moves a board to long-term storage, making it read-only and removing it from your active boards list. Archived boards are stored in Azure Blob Storage.

### How does archiving work?
1. User clicks "Archive board"
2. Message sent to Azure Service Bus queue
3. Azure Function processes archiving:
   - Exports board data to Blob Storage
   - Updates database status
   - Creates archivation log
4. Board moved to Archive page

### How do I archive a board?
1. Open Board Settings
2. In General tab, click "Archive board"
3. Confirm in dialog
4. Board will be archived asynchronously

**Note**: Only Owner can archive boards.

### Where can I see archived boards?
Click the Archive icon in the Home page header to view all archived boards at `/archive`.

### How do I unarchive (restore) a board?
1. Go to Archive page
2. Find the board
3. Click the Unarchive icon
4. Confirm restoration
5. Board returns to active boards

### What happens to archived boards?
- Stored in Azure Blob Storage as JSON
- Marked as archived in database
- Not visible in regular board list
- Displayed with reduced opacity and grayscale effect
- Can be restored anytime

### Archiving process flow
```
User Action → Service Bus Queue → Azure Function
  ↓                                      ↓
Archive Log (Processing)      Export to Blob Storage
  ↓                                      ↓
Update Board Status            Archive Log (Completed)
```

---

## Attachments

### What are attachments?
Files uploaded to tasks (documents, images, spreadsheets, etc.) stored in Azure Blob Storage.

### How do I add attachments?
1. Open a task
2. Click "Manage attachments"
3. **Method 1**: Drag files into the drop zone
4. **Method 2**: Click to browse and select files
5. Files upload automatically

### Supported file types
- **Documents**: PDF, Word (.doc, .docx), Text (.txt), RTF, ODT
- **Spreadsheets**: Excel (.xls, .xlsx), CSV, ODS
- **Images**: JPG, PNG, GIF, BMP, SVG, WebP
- **Video**: MP4, AVI, MOV, WMV, MKV
- **Audio**: MP3, WAV, FLAC, AAC, OGG

### File size limits
- Maximum: 10 MB per file
- Files larger than limit are rejected with warning

### How do I view attachments?
**In Task Dialog**:
- List of all attachments with icons based on file type
- File name and size displayed
- Click icon or name to open in new tab
- Click download button to save to device

### How do I download attachments?
Click the download icon next to the attachment name. File downloads to your device.

### How do I rename attachments?
1. Click "Manage attachments"
2. Click the edit (pencil) icon
3. Enter new name in dialog
4. Press Enter or click "Rename"

### How do I delete attachments?
1. Click "Manage attachments"
2. Click the trash icon
3. Confirm deletion

### File type icons
- 📄 Documents
- 📊 Spreadsheets
- 🎵 Audio files
- 🎬 Video files
- 🖼️ Images
- 📎 Unknown types

---

## Comments

### What are comments?
Discussion threads attached to tasks. Team members can communicate about task details, progress, or blockers.

### How do I add a comment?
1. Open a task
2. Click "Comments" to expand section
3. Type your message in the text area
4. Click "Send" or press Ctrl+Enter

### Comment features
- Real-time updates via SignalR
- User avatar and name displayed
- Timestamp shown
- Infinite scroll loading (loads more as you scroll up)

### Can I edit comments?
Not currently implemented (future feature).

### Can I delete comments?
Not currently implemented (future feature).

### How are comments loaded?
- Initial load: 7 most recent comments
- Scroll up: Load previous comments automatically
- Newest comments at bottom (chat-style)

---

## Drag & Drop

### What can I drag and drop?

#### 1. Tasks
- **Within column**: Reorder tasks by dragging up/down
- **Between columns**: Move task to different status by dragging to another column
- **Visual feedback**: Placeholder shows drop location

#### 2. Columns
- **Reorder columns**: Drag column headers left/right to reorder
- **Permission**: Admin or Owner only

#### 3. Files
- **Attachments**: Drag files into the "Manage attachments" dialog drop zone
- **Visual feedback**: Drop zone highlights when dragging files over it

### How does task drag & drop work?
1. Click and hold on a task card
2. Drag to desired position
3. Release to drop
4. Task updates immediately
5. All team members see the change in real-time

### Can I drag multiple tasks at once?
No, only one task can be dragged at a time.

### What happens if drag & drop fails?
- Error message shown via snackbar
- Task returns to original position
- No data is lost

---

## Search & Navigation

### How do I search for users?
**In Board Settings (Add members)**:
1. Go to Members tab
2. Click "Invite a user"
3. Type in search box
4. Search by display name or tag
5. Select from autocomplete results

**In Task Dialog (Assign member)**:
1. Open Assignee dropdown
2. Type to filter members
3. Select from filtered list

### How do I navigate between boards?
- **Home page**: Click board card to open
- **Archive page**: Click Archive icon in header
- **Back button**: Return to home from archive

### What's in the header?
- **Left**: App logo (links to home)
- **Center**: Board title (on board pages)
- **Right**: 
  - Search bar (future feature)
  - Notifications bell
  - User avatar → Profile menu
  - Archive icon (on home page)
  - Back arrow (on archive page)

---

## User Profile

### How do I access my profile?
Click your avatar in the top-right corner → "Profile"

### What can I edit in my profile?
1. **Display Name**: Your visible name
2. **Email**: Contact email
3. **Tag**: Unique username (starting with @)
4. **Avatar**: Profile picture

### How do I change my avatar?
1. Go to Profile page
2. Click "Change photo"
3. **Method 1**: Drag and drop image
4. **Method 2**: Click to select image
5. Image uploads to Azure Blob Storage
6. Avatar updates everywhere immediately

### Supported avatar formats
- JPG, PNG, GIF
- Maximum size: 5 MB (recommended)

### How do I log out?
Click your avatar → "Logout"

---

## Notifications

### What notifications exist?
(Future feature - currently shows UI placeholder)

### Planned notification types
- Task assigned to you
- Comment on your task
- Board invitation
- Due date approaching
- Task status changed

---

## Technical Details

### Real-time updates
TaskTracker uses SignalR for real-time collaboration:
- Task updates broadcast to all board members
- Column changes synchronized instantly
- Member presence (online/offline status)
- New comments appear immediately

### Data persistence
- **SQL Server**: Primary data storage (boards, tasks, users, etc.)
- **Azure Blob Storage**: File attachments and archived boards
- **Azure Service Bus**: Message queue for archiving
- **In-memory cache**: Session data and JWT tokens

### File handling
- Files uploaded to Azure Blob Storage
- Unique blob names prevent conflicts
- URL returned and stored in database
- Download via direct blob URL

### Security
- JWT authentication with refresh tokens
- Role-based authorization
- CORS configured for API access
- Secure file upload with size validation

---

## Common Questions

### Q: Can I use TaskTracker offline?
A: No, TaskTracker requires internet connection for real-time collaboration.

### Q: How many boards can I create?
A: No limit on board creation.

### Q: How many members can a board have?
A: No hard limit, but performance optimal up to 50-100 active members.

### Q: Can I export board data?
A: Archived boards are exported as JSON to Blob Storage. Manual export not yet available.

### Q: Can I import tasks from other tools?
A: Not currently supported (future feature).

### Q: Is there a mobile app?
A: No native app, but the web UI is responsive and mobile-friendly.

### Q: Can I customize column colors?
A: Not currently, columns use system theme.

### Q: Can I set recurring tasks?
A: Not currently supported (future feature).

### Q: Can I add subtasks?
A: Not currently supported (future feature).

### Q: Can I add task labels/tags?
A: Not currently supported (future feature).

### Q: Can I filter or sort tasks?
A: Not currently supported (future feature).

### Q: Can I see task history?
A: Partially - archivation logs track board changes. Task-level history is a future feature.

---

## Troubleshooting

### I can't log in
- Check your tag/email spelling
- Verify password is correct
- Ensure account exists (try signing up)
- Check internet connection

### Board not loading
- Refresh the page
- Check if board was archived
- Verify you have access (member list)
- Check console for errors

### Drag & drop not working
- Ensure you have Member role or higher
- Try refreshing the page
- Check if board is archived (read-only)

### Files not uploading
- Check file size (max 10 MB)
- Verify file type is supported
- Check internet connection
- Try refreshing and uploading again

### Real-time updates not working
- Check SignalR connection (console logs)
- Refresh the page
- Verify internet connection

### Archive button missing
- Only Owner can archive boards
- Check your role in Board Settings

---

## Best Practices

### Board organization
- Use clear, descriptive board titles
- Add board descriptions for context
- Keep column names short and clear
- Archive completed projects

### Task management
- Write descriptive task titles
- Add details in task descriptions
- Set realistic due dates
- Assign tasks to specific members
- Use priority levels appropriately

### Collaboration
- Invite only necessary team members
- Assign appropriate roles
- Use comments for communication
- Keep attachments organized

### Performance
- Archive old boards to keep home clean
- Delete unnecessary attachments
- Limit board members to active users

---

## Updates & Roadmap

### Recent features
- Attachment management with rename/delete
- Archived boards page
- User avatars
- Board archiving to Blob Storage
- Real-time collaboration via SignalR

### Planned features
- Advanced search and filters
- Task labels and tags
- Subtasks
- Task templates
- Export/import functionality
- Email notifications
- Task history/audit log
- Board templates
- Time tracking
- Calendar view
- Recurring tasks

---

## Support

### Getting help
For technical issues or feature requests, contact the development team or check the GitHub repository.

### Reporting bugs
Include:
- Steps to reproduce
- Expected vs actual behavior
- Browser and version
- Console errors (if any)
- Screenshots

---

**Last Updated**: January 2025
**Version**: 1.0
**AI Chatbot Version**: Compatible with all TaskTracker versions
