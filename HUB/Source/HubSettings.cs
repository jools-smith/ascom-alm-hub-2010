using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace AscomEntitlementHub
{
    public sealed class CryptAES
    {
        static byte[] _salt = Encoding.ASCII.GetBytes("o6806642kbM7c5");

        /// <summary>
        /// Encrypt the given String using AES.  The String can be decrypted using 
        /// DecryptStringAES().  The sharedSecret parameters must match.
        /// </summary>
        /// <param name="plainText">The text to encrypt.</param>
        /// <param name="sharedSecret">A password used to generate a key for encryption.</param>
        public String EncryptStringAES(String plainText, String sharedSecret)
        {
            if (String.IsNullOrEmpty(plainText))
                throw new ArgumentNullException("plainText");
            if (String.IsNullOrEmpty(sharedSecret))
                throw new ArgumentNullException("sharedSecret");

            String outStr = null;                       // Encrypted String to return
            RijndaelManaged aesAlg = null;              // RijndaelManaged object used to encrypt the data.

            try
            {
                // generate the key from the shared secret and the salt
                Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(sharedSecret, _salt);

                // Create a RijndaelManaged object
                aesAlg = new RijndaelManaged();
                aesAlg.Key = key.GetBytes(aesAlg.KeySize / 8);

                // Create a decryptor to perform the stream transform.
                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                // Create the streams used for encryption.
                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    // prepend the IV
                    msEncrypt.Write(BitConverter.GetBytes(aesAlg.IV.Length), 0, sizeof(int));
                    msEncrypt.Write(aesAlg.IV, 0, aesAlg.IV.Length);
                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                        {
                            //Write all data to the stream.
                            swEncrypt.Write(plainText);
                        }
                    }
                    outStr = Convert.ToBase64String(msEncrypt.ToArray());
                }
            }
            finally
            {
                // Clear the RijndaelManaged object.
                if (aesAlg != null)
                {
                    aesAlg.Clear();
                }
            }

            // Return the encrypted bytes from the memory stream.
            return outStr;
        }

        /// <summary>
        /// Decrypt the given string.  Assumes the String was encrypted using 
        /// EncryptStringAES(), using an identical sharedSecret.
        /// </summary>
        /// <param name="cipherText">The text to decrypt.</param>
        /// <param name="sharedSecret">A password used to generate a key for decryption.</param>
        public String DecryptStringAES(String cipherText, String sharedSecret)
        {
            if (String.IsNullOrEmpty(cipherText))
                throw new ArgumentNullException("cipherText");
            if (String.IsNullOrEmpty(sharedSecret))
                throw new ArgumentNullException("sharedSecret");

            // Declare the RijndaelManaged object
            // used to decrypt the data.
            RijndaelManaged aesAlg = null;

            // Declare the String used to hold
            // the decrypted text.
            String plaintext = null;

            try
            {
                // generate the key from the shared secret and the salt
                Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(sharedSecret, _salt);

                // Create the streams used for decryption.                
                byte[] bytes = Convert.FromBase64String(cipherText);
                using (MemoryStream msDecrypt = new MemoryStream(bytes))
                {
                    // Create a RijndaelManaged object
                    // with the specified key and IV.
                    aesAlg = new RijndaelManaged();
                    aesAlg.Key = key.GetBytes(aesAlg.KeySize / 8);
                    // Get the initialization vector from the encrypted stream
                    aesAlg.IV = ReadByteArray(msDecrypt);
                    // Create a decrytor to perform the stream transform.
                    ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader srDecrypt = new StreamReader(csDecrypt))

                            // Read the decrypted bytes from the decrypting stream
                            // and place them in a string.
                            plaintext = srDecrypt.ReadToEnd();
                    }
                }
            }
            finally
            {
                // Clear the RijndaelManaged object.
                if (aesAlg != null)
                    aesAlg.Clear();
            }

            return plaintext;
        }

        static byte[] ReadByteArray(Stream s)
        {
            byte[] rawLength = new byte[sizeof(int)];
            if (s.Read(rawLength, 0, rawLength.Length) != rawLength.Length)
            {
                throw new SystemException("Stream did not contain properly formatted byte array");
            }

            byte[] buffer = new byte[BitConverter.ToInt32(rawLength, 0)];
            if (s.Read(buffer, 0, buffer.Length) != buffer.Length)
            {
                throw new SystemException("Did not read byte array properly");
            }

            return buffer;
        }
    }

    public class HubSettings
    {
        public HashSet<String> HiddenKeys
        {
            get
            {
                return new HashSet<String>(ConfigurationManager.AppSettings["hub.hidden"].Split(','));
            }
        }

        public String MakeDescription(String notes = null)
        {
            var bfr = new StringBuilder();

            if (!String.IsNullOrWhiteSpace(notes))
            {
                bfr.AppendFormat("{0} ", notes.Trim());
            }    

            var version = Assembly.GetExecutingAssembly().GetName().Version;

            bfr.AppendFormat("Editied by Ascom Hub v{0}.{1}.{2}.{3} - UTC:{4}",
                version.Major,
                version.Minor,
                version.Build,
                version.MinorRevision,
                ZuluTime);

            return bfr.ToString();
        }

        public String ZuluTime
        {
            get
            {
                return DateTime.UtcNow.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss");
            }
        }
        public String Encode(String plaintext)
        {
            return Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    Global.Crypto.EncryptStringAES(plaintext, SecretKey)));
        }

        public String Decode(String ciphertext)
        {
            return Global.Crypto.DecryptStringAES(
                Encoding.UTF8.GetString(
                    Convert.FromBase64String(ciphertext)), SecretKey);
        }

        public String SecretKey
        {
            get
            {
                return Encoding.UTF8.GetString(
                    Convert.FromBase64String(
                        ConfigurationManager.AppSettings["hub.credentials"]));
            }
        }

        public String UserId
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.user.id"];
            }
        }
        public Boolean PasswordEncryption
        {
            get
            {
                bool useEncryption = false;

                if (bool.TryParse(ConfigurationManager.AppSettings["hub.user.password.encryption"], out useEncryption))
                {
                    return useEncryption;
                }
                else
                {
                    return false;
                }
            }
        }

        public Boolean DebugEnabled
        {
            get
            {
                bool value = false;

                bool.TryParse(ConfigurationManager.AppSettings["hub.debug"], out value);

                return value;
            }
        }
        public String UserPasswordPlaintext
        {
            get
            {
                var value = ConfigurationManager.AppSettings["hub.user.password"];

                if (PasswordEncryption)
                { 
                    value = Decode(value);
                }
                return value;
            }

        }
        public String UserPassword
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.user.password"];
            }
        }
        public String FnoHost
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.fno.host"];
            }
        }
        public String FnoPort
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.fno.port"];
            }
        }
        public String FnoDomain
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.fno.domain"];
            }
        }

        public String FnePublisher
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.fne.publisher"];
            }
        }
        public Boolean FnoUseSsl
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.fno.ssl"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean GetAvailableServersIncludeSuborgs
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.getAvailableServers.includeSuborgs"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean GetAvailableServersUseFilter
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.getAvailableServers.useFilter"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean DumpEnabled
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.dump.enable"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean DumpIndented
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.dump.indented"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean DumpIgnoreNulls
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["hub.dump.ignore-nulls"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean MessageIndented
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["message.indented"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public Boolean MessageIgnoreNulls
        {
            get
            {
                bool value;

                if (Boolean.TryParse(ConfigurationManager.AppSettings["message.ignore-nulls"], out value))
                {
                    return value;
                }

                return false;
            }
        }
        public String DumpPath
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.dump.filepath"];
            }
        }
        public String MessageArchivePath
        {
            get
            {
                return ConfigurationManager.AppSettings["message.archive.path"];
            }
        }
        public DateTime MessageArchiveThreshold
        {
            get
            {
                DateTime threshold = DateTime.MinValue;

                Int32 days;

                if (Int32.TryParse(ConfigurationManager.AppSettings["message.archive.threshold"], out days))
                {
                    threshold = DateTime.Today.Subtract(new TimeSpan(days, 0, 0, 0));
                }

                return threshold;
            }
        }
        public Int32 HubBatchSize
        {
            get
            {
                Int32 batchSize = 25;

                if (Int32.TryParse(ConfigurationManager.AppSettings["hub.batchSize"], out batchSize))
                {
                    return batchSize;
                }
                else
                {
                    return 50;
                }
            }
        }
        public String MemberPrivilegeDefault
        {
            get
            {
                return ConfigurationManager.AppSettings["member.privilege.default"];
            }
        }
        public String MemberPrivilegeAdmin
        {
            get
            {
                return ConfigurationManager.AppSettings["member.privilege.admin"];
            }
        }
        public String MemberPrivilegeDownload
        {
            get
            {
                return ConfigurationManager.AppSettings["member.privilege.download"];
            }
        }
        public String MemberPrivilegeMoveHostDevice
        {
            get
            {
                return ConfigurationManager.AppSettings["member.privilege.move-device"];
            }
        }
        public String MemberPrivilegeTransferSplit
        {
            get
            {
                return ConfigurationManager.AppSettings["member.privilege.transfer-split"];
            }
        }
        public String DumpFilename
        {
            get
            {
                return ConfigurationManager.AppSettings["hub.dump.filename"];
            }
        }
        public Tuple<String, String, String, Boolean> MessageQueueDetails(QueueType endpoint)
        {
            switch (endpoint)
            {
                case QueueType.SUCCESS:
                    return new Tuple<String, String, String, Boolean>(
                        ConfigurationManager.AppSettings["message.queue.success.uri"],
                        ConfigurationManager.AppSettings["message.queue.success.name"],
                        ConfigurationManager.AppSettings["message.queue.success.label"],
                        Boolean.Parse(ConfigurationManager.AppSettings["message.queue.success.archive"]));
                case QueueType.FAIL:
                    return new Tuple<String, String, String, Boolean>(
                        ConfigurationManager.AppSettings["message.queue.fail.uri"],
                        ConfigurationManager.AppSettings["message.queue.fail.name"],
                        ConfigurationManager.AppSettings["message.queue.fail.label"],
                        Boolean.Parse(ConfigurationManager.AppSettings["message.queue.fail.archive"]));
                case QueueType.ERROR:
                    return new Tuple<String, String, String, Boolean>(
                        ConfigurationManager.AppSettings["message.queue.error.uri"],
                        ConfigurationManager.AppSettings["message.queue.error.name"],
                        ConfigurationManager.AppSettings["message.queue.error.label"],
                        Boolean.Parse(ConfigurationManager.AppSettings["message.queue.error.archive"]));
                case QueueType.INFO:
                    return new Tuple<String, String, String, Boolean>(
                        ConfigurationManager.AppSettings["message.queue.info.uri"],
                        ConfigurationManager.AppSettings["message.queue.info.name"],
                        ConfigurationManager.AppSettings["message.queue.info.label"],
                        Boolean.Parse(ConfigurationManager.AppSettings["message.queue.info.archive"]));
                case QueueType.DEBUG:
                    return new Tuple<String, String, String, Boolean>(
                        ConfigurationManager.AppSettings["message.queue.debug.uri"],
                        ConfigurationManager.AppSettings["message.queue.debug.name"],
                        ConfigurationManager.AppSettings["message.queue.debug.label"],
                        Boolean.Parse(ConfigurationManager.AppSettings["message.queue.debug.archive"]));
            }
            // TODO
            throw new NotSupportedException(MethodBase.GetCurrentMethod().Name);
        }
    }
}