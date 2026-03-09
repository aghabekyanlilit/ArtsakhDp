const fs = require('fs');
const spawn = require('child_process').spawn;
const path = require('path');

// Define the project root directory and the cert folder
const certDir = 'cert';

// Ensure the cert directory exists, if not, create it
if (!fs.existsSync(certDir)) {
  fs.mkdirSync(certDir, { recursive: true });
}

// Determine the certificate name
const certificateArg = process.argv.map(arg => arg.match(/--name=(?<value>.+)/i)).filter(Boolean)[0];
const certificateName = certificateArg ? certificateArg.groups.value : process.env.npm_package_name;

if (!certificateName) {
  console.error(
    'Invalid certificate name. Run this script in the context of an npm/yarn script or pass --name=<<app>> explicitly.'
  );
  process.exit(-1);
}

// Define file paths for private key and certificate in the project root cert folder
const certFilePath = path.join(certDir, `${certificateName}.pem`);
const keyFilePath = path.join(certDir, `${certificateName}.key`);

// Function to check if a file is valid (not empty and contains certificate data)
function isValidCertificate(filePath) {
  if (!fs.existsSync(filePath)) {
    return false;
  }

  const data = fs.readFileSync(filePath, 'utf8');
  // Basic checks for certificate validity
  return data.includes('-----BEGIN CERTIFICATE-----') && data.includes('-----END CERTIFICATE-----');
}

// Function to check if a file is valid (not empty and contains key data)
function isValidKey(filePath) {
  if (!fs.existsSync(filePath)) {
    return false;
  }

  const data = fs.readFileSync(filePath, 'utf8');
  // Basic checks for key validity
  return data.includes('-----BEGIN PRIVATE KEY-----') && data.includes('-----END PRIVATE KEY-----');
}

// Generate the certificate if it does not exist or is not valid
if (!isValidCertificate(certFilePath) || !isValidKey(keyFilePath)) {
  console.log('Generating new certificate and key...');
  spawn('dotnet', ['dev-certs', 'https', '--export-path', certFilePath, '--format', 'Pem', '--no-password'], {
    stdio: 'inherit',
  }).on('exit', code => process.exit(code));
} else {
  console.log(`Certificate and key are valid and already exist at ${certDir}`);
}
