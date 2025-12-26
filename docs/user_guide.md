## SMaRT Transfer User Guide

This guide walks you through configuring SMaRT Transfer to move files and data to Sixth Sense Intelligence SFTP servers, from first run to validating transfers.

---

## 1. Accessing the Web Interface

1. **Start SMaRT Transfer**
   - On Windows, run `SMaRTTransfer.Web.exe` (or configure it to start with Windows using Task Scheduler as described in the main `README.md`).
   - On macOS/Linux, run the Web project with `dotnet run -c Release` from `src/SMaRTTransfer.Web`.
2. **Open the UI in a browser**
   - Navigate to `http://localhost:9876` (or the URL configured in `appsettings.json`).

_Screenshot: ![screenshot of the SMaRT Transfer home/dashboard page in the browser.](SS1.png)


## 2. Configuring Connections

Connections define where data comes from (sources) and where it goes (destinations).

### 2.1 Creating a Source Connection

1. In the web UI, go to the **Connections** section/tab.
2. Click **Add Connection** / **New Connection**.
3. Choose a **Connection Type**, for example:
   - **Redshift** database
   - **File System** / local folder
4. Fill in the required fields:
   - For **Redshift**:
     - Host, Port
     - Database name
     - Username and Password
   - For **File System**:
     - Base folder path to watch
     - File pattern(s) (e.g. `*.csv`, `orders_*.txt`)
5. Click **Save**.

_Screenshot: ![screenshot of the “New Source Connection” form with fields filled in.](SS2.png)

### 2.2 Creating an SFTP Destination Connection

1. In the **Connections** section/tab, choose to add a **Destination** connection.
2. Select **SFTP** (or the equivalent destination type).
3. Provide the destination details:
   - Hostname (e.g. the Sixth Sense Intelligence SFTP host)
   - Port (typically `22`)
   - Username
   - Authentication:
     - Password, or
     - SSH private key and (optionally) passphrase
   - Remote folder path where files should be uploaded.
4. Click **Save**.

_Screenshot: ![screenshot of the “New SFTP Destination Connection” form.](SS3.png)

 
### 2.3 Testing Connections

1. In the **Connections** list, locate your new source and destination entries.
2. Use the **Test** button (or equivalent) next to each connection.
3. Confirm that:
   - Database or filesystem sources are reachable.
   - SFTP destinations can authenticate and access the configured remote path.

_Screenshot: ![screenshot of the Connections list showing successful test results.](SS4.png)

## 3. Creating Transfer Jobs

Transfer jobs define **what** to move, **from where**, **to where**, and **when**.

### 3.1 Creating a New Job

1. Navigate to the **Transfer Jobs** section/tab.
2. Click **Create New Job**.
3. Configure the job:
   - **Job Name**: A descriptive name (e.g. `Nightly Orders to SSI SFTP`).
   - **Source**: Select the previously created source connection.
   - **Destination**: Select the SFTP destination connection.
   - **Transformation / Query / Pattern**:
     - For database sources: provide an SQL query whose results will be exported to CSV.
     - For file-system sources: specify file patterns or filters to select which files to send.
   - **File naming options** (if available): configure naming templates (e.g. including date/time tokens).

_Screenshot: ![screenshot of the “Create Transfer Job” form with source, destination, and query/pattern configured.](SS5.png)

### 3.2 Scheduling the Job

1. In the job configuration, locate the **Schedule** settings.
2. Choose an appropriate schedule type, such as:
   - **Manual** – only runs when you trigger it.
   - **Daily** – runs once per day at a specified time.
   - **Weekly** – runs on selected days of the week.
   - **Monthly** – runs on specific days of the month.
   - **Watch for Changes** – monitors a folder for new or changed files and transfers them automatically.
3. Save the job. It should now appear in the Transfer Jobs list with its schedule.

_Screenshot: ![screenshot of schedule options for a job.](SS6.png)


## 4. Testing Transfers

Before relying on automated schedules, you should run a manual test.

### 4.1 Manual Test Run

1. Go to the **Transfer Jobs** list.
2. Locate the job you want to test.
3. Use the **Run Now** / **Run Manually** action.
4. Wait for the job to complete and note the status (e.g. Success/Failed).

_Screenshot: ![screenshot of the Transfer Jobs list showing a job being run manually](SS7.png) and ![its status changing to Success](SS8.png)


### 4.2 Verifying Files on the Destination

1. Connect to the target SFTP server using your preferred SFTP client or terminal.
2. Navigate to the configured remote folder.
3. Confirm that the expected files exist and that their content is correct (e.g. CSV structure, row counts).

_Screenshot: ![screenshot of an SFTP client window showing files uploaded by SMaRT Transfer.](SS9.png)


## 5. Monitoring and Logs

### 5.1 Viewing Logs in the Web UI

1. Open the **Logs** or **Activity** section/tab in the web UI.
2. Filter by job name, status, or time range as needed.
3. Review entries for:
   - Successful transfers.
   - Errors (authentication failures, network issues, invalid paths, etc.).

_Screenshot: ![ screenshot of the Logs screen showing a list of recent transfer attempts](SS10.png)


## 6. Updating and Managing Jobs

### 6.1 Editing Existing Jobs

1. Go to **Transfer Jobs**.
2. Click **Edit** on the job you want to change.
3. Adjust the query, patterns, schedule, or connections.
4. Save the changes and, if appropriate, run a manual test to validate.

_Screenshot: ![screenshot of the Edit Job screen showing changes to a job’s schedule or query](SS11.png)

## 7. Common Setup Patterns for Clients

Below are typical configurations used by clients transferring to Sixth Sense Intelligence SFTP servers:

- **Database export to SFTP **:
  - Source: Redshift connection with a scheduled SQL export.
  - Destination: SSI SFTP connection.
  - Schedule: nightly or hourly depending on data volume.

Ensure that:

- Network connectivity to the SSI SFTP host is allowed (port 22).
- Credentials or SSH keys provided by SSI are configured correctly in the destination connection.


## 8. Summary Checklist

Use this checklist to verify your SMaRT Transfer setup:

- [ ] Web UI accessible at the expected URL.
- [ ] At least one **Source** connection configured and tested.
- [ ] At least one **SFTP Destination** connection configured and tested.
- [ ] One or more **Transfer Jobs** created with correct sources, destinations, and schedules.
- [ ] Manual test run completed successfully.
- [ ] Destination SFTP folder contains expected test files.
- [ ] Logs show successful runs with no unresolved errors.
- [ ] On Windows, Task Scheduler (or other mechanism) is configured so SMaRT Transfer starts automatically when required.




