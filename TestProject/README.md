# File Browser Web Application

A comprehensive single-page application (SPA) for browsing, searching, and managing files and directories on the web server. Built with ASP.NET Core Web API backend and vanilla JavaScript frontend.

## Features

### Core Functionality
- **Directory Browsing**: Navigate through server directories with breadcrumb navigation
- **File Search**: Real-time search across files and folders with recursive directory scanning
- **Deep Linking**: URL-based state management - all navigation states are bookmarkable
- **File Upload**: Drag-and-drop or click-to-upload with progress feedback
- **File Download**: Direct download of files from the browser
- **File Management**: Delete files and folders, create new folders

### Advanced Features
- **Performance Optimized**: Async file operations with efficient directory scanning
- **Security**: Path traversal protection and safe file handling
- **Statistics**: Real-time file/folder counts and size calculations
- **Responsive Design**: Mobile-friendly interface with adaptive layouts
- **Error Handling**: Comprehensive error handling with user-friendly messages
- **File Type Icons**: Visual file type indicators based on extensions

## Architecture

### Backend (ASP.NET Core)
- **FileController**: Main API controller handling all file operations
- **Security**: Path sanitization and traversal protection
- **Configuration**: Configurable home directory via appsettings.json
- **Logging**: Structured logging for operations and errors
- **CORS**: Configured for development scenarios

### Frontend (Vanilla JavaScript)
- **Single Page Application**: No page refreshes, smooth navigation
- **Router**: Custom URL-based routing system
- **State Management**: URL parameters maintain application state
- **API Client**: Fetch-based HTTP client with error handling
- **UI Components**: Modular, reusable UI components

## API Endpoints

### File Operations
- `GET /api/file/browse?path={path}` - Browse directory contents
- `GET /api/file/search?query={query}&path={path}` - Search files and folders
- `POST /api/file/upload` - Upload files (supports multiple files)
- `GET /api/file/download?path={path}` - Download files
- `DELETE /api/file/delete?path={path}&type={type}` - Delete files/folders
- `POST /api/file/create-folder` - Create new folders

### System Endpoints  
- `GET /test` - API health and endpoint information
- `GET /test/health` - System health check

## Configuration

### appsettings.json
```json
{
  "FileSystem": {
    "HomeDirectory": "C:\\FileBrowserDemo"
  }
}
```

The home directory will be created automatically if it doesn't exist, along with sample files for demonstration.

## Setup and Installation

### Prerequisites
- .NET 6.0 SDK or later
- Visual Studio 2022 or VS Code
- Modern web browser

### Running the Application
1. Clone/download the project
2. Open in Visual Studio
3. Update the `FileSystem:HomeDirectory` in appsettings.json if desired
4. Run the project (F5 or `dotnet run`)
5. Navigate to `https://localhost:7146`

### Development URLs
- Application: `https://localhost:7146`
- API Base: `https://localhost:7146/api/file`
- Health Check: `https://localhost:7146/test/health`

## Code Highlights

### Security Features
- Path traversal protection with `GetSafePath()` method
- File upload validation and size limits
- Unauthorized access handling for system directories

### Performance Optimizations
- Async file operations for large directories
- Lazy loading of directory statistics
- Search result limiting to prevent timeouts
- Efficient file streaming for downloads

### User Experience
- Drag-and-drop file uploads
- Real-time feedback for all operations
- Breadcrumb navigation with clickable path segments
- Responsive design for mobile devices
- File type icons for visual clarity

## Technical Implementation Details

### File Upload Handling
- Multi-file upload support
- Automatic duplicate file renaming
- Progress feedback during uploads
- File size validation (100MB limit)

### Search Implementation
- Recursive directory traversal
- Case-insensitive filename matching
- Result pagination to prevent browser overload
- Search scope limited to current directory tree

### Deep Linking Strategy
- URL parameters encode application state
- Browser back/forward button support
- Bookmarkable URLs for all application states
- Clean URL structure without hash fragments

## Browser Compatibility
- Chrome/Edge (recommended)
- Firefox
- Safari
- Mobile browsers (responsive design)

## File Size and Upload Limits
- Maximum file upload: 100MB (configurable)
- Directory traversal: Unlimited depth
- Search results: Limited to 150 items for performance

## Error Handling
- Network error recovery
- File access permission handling
- Invalid path protection
- User-friendly error messages
- Automatic error message dismissal

## Future Enhancements
- File preview functionality
- Bulk file operations
- File compression/decompression
- User authentication and permissions
- File sharing capabilities
- Advanced search filters

This project demonstrates modern web development practices with a focus on performance, security, and user experience while maintaining clean, maintainable code architecture.