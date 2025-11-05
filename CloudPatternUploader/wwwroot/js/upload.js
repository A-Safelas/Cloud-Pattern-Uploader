// Wait for the entire page to load before running our code
document.addEventListener('DOMContentLoaded', () => {

    // Get references to our HTML elements
    const fileInput = document.getElementById('fileInput');
    const uploadButton = document.getElementById('uploadButton');
    const statusDiv = document.getElementById('status');

    // Attach an event listener to the upload button
    uploadButton.addEventListener('click', async () => {
        const file = fileInput.files[0];

        if (!file) {
            updateStatus('Please select a file first.', 'alert-warning');
            return;
        }

        // Disable the button to prevent multiple clicks during upload
        uploadButton.disabled = true;
        uploadButton.textContent = 'Uploading...';

        try {
            // --- VALET KEY PATTERN (Part 1: Requesting the Key) ---
            // Step 1: Ask our backend for a secure SAS token (the Valet Key)
            updateStatus('Requesting permission to upload...', 'alert-info');
            const response = await fetch(`/api/Storage/GetUploadSasToken?fileName=${encodeURIComponent(file.name)}`);

            if (!response.ok) {
                throw new Error('Could not get the upload token from the server.');
            }

            const data = await response.json();
            const sasUri = data.sasUri;

            // --- RETRY PATTERN ---
            // Step 2: Attempt to upload the file using the SAS token, with retries
            const maxRetries = 3;
            let success = false;

            for (let attempt = 1; attempt <= maxRetries; attempt++) {
                updateStatus(`Attempting to upload... (Attempt ${attempt} of ${maxRetries})`, 'alert-info');

                try {
                    const uploadResponse = await fetch(sasUri, {
                        method: 'PUT',
                        body: file,
                        headers: {
                            'x-ms-blob-type': 'BlockBlob'
                        }
                    });

                    if (uploadResponse.ok) {
                        updateStatus(`Success! File '${file.name}' uploaded.`, 'alert-success');
                        success = true;
                        break; // Exit the loop on success
                    } else {
                        // The server responded with an error (e.g., token expired)
                        throw new Error(`Server returned status ${uploadResponse.status}: ${uploadResponse.statusText}`);
                    }
                } catch (error) {
                    // This catches network errors or the error thrown above
                    console.error(`Attempt ${attempt} failed:`, error);
                    if (attempt < maxRetries) {
                        // Wait before the next retry
                        await new Promise(resolve => setTimeout(resolve, 2000)); // Wait 2 seconds
                    }
                }
            }

            if (!success) {
                throw new Error(`Failed to upload the file after ${maxRetries} attempts.`);
            }

        } catch (error) {
            // This is the final catch block for any failure in the process
            console.error('Upload process failed:', error);
            updateStatus(`Error: ${error.message}`, 'alert-danger');
        } finally {
            // Re-enable the button whether the upload succeeded or failed
            uploadButton.disabled = false;
            uploadButton.textContent = 'Upload File';
            fileInput.value = ''; // Clear the file input
        }
    });

    // A helper function to update the status message and its color
    function updateStatus(message, alertClass) {
        statusDiv.textContent = message;
        // The 'alert-secondary' etc. classes are from Bootstrap for styling
        statusDiv.className = `alert ${alertClass}`;
    }
});