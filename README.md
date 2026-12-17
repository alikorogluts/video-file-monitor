# Database file monitor

A .NET Framework 4.7.2 Windows service that compares files on disk with records in a MySQL database and logs missing files.

## Review the service

[Service1.cs](kontrol_revis/Service1.cs) starts the timer, reads the `data` table and compares it with the local file list. Check the timer interval, directory paths, log destination and database write path before installing the service. Set `VIDEO_DIRECTORY` and `VIDEO_DB_CONNECTION` in the service environment. The default scan only reports missing paths in `%ProgramData%\DbControlServices\missing.log`. Grant the service account write access to that log folder.

Set `VIDEO_INSERT_MISSING=1` only after verifying the schema on a test database. Inserts supply just `video_yolu` in the form `videolar\filename`. Other required columns must have defaults or be generated. Enforce a unique key on the path if multiple writers share the table and use a transactional storage engine. Restart the service after changing its environment.

## Build and validate

1. On Windows, install Visual Studio with .NET desktop development and the .NET Framework 4.7.2 targeting pack.
2. Open [kontrol_revis.sln](kontrol_revis.sln), restore [NuGet packages](kontrol_revis/packages.config) and build the solution.
3. Prepare a test folder, a separate MySQL schema and a writable log folder. Check the service account permissions in the [installer](kontrol_revis/ProjectInstaller.Designer.cs).
4. In an isolated service environment, compare a matching file and a missing file against the log. Stop the service before changing paths.

The executable uses the Windows Service Control Manager lifecycle. Building the solution does not register or start the service.
