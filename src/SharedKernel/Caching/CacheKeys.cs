namespace ApiGw.SharedKernel.Caching
{
    public static class CacheKeys
    {
        public static class Otp
        {
            public const string is_autofetch_alpha_numeric = "IS_OTP_AUTO_ALPHA_NUMERIC";
            public const string autofetch_fixed_msisdn = "OTP_AUTO_FIXED_MSISDN";
            public const string autofetch_otp_length = "OTP_AUTO_LENGTH";
            public const string is_autofetch_numeric = "IS_OTP_AUTO_NUMERIC";
            public const string autofetch_max_mismatch_limit = "OTP_AUTO_MAX_MISMATCH_LIMIT";
            public const string autofetch_max_resend_limit = "OTP_AUTO_MAX_RESEND_LIMIT";
            public const string autofetch_retry_interval = "OTP_AUTO_RETRY_INTERVAL_SECONDS";
            public const string autofetch_otp_expiry_minutes = "OTP_AUTO_EXPIRY_MINUTES";
            public const string autofetch_expiry_type = "OTP_AUTO_EXPIRY_TYPE";
            public const string autofetch_la_number = "OTP_AUTO_LA_NUMBER";
            public const string autofetch_otp_index = "OTP_AUTO_INDEX";
            public const string autofetch_otp_retailer_block_hours = "OTP_AUTO_RETAILER_BLOCK_HOURS";

            public const string otp_breach_block_message = "OTP_BREACH_MESSAGE";
        }

        public const string autofetch_config_dto = "autofetch_config_dto";
        public const string session_expiry_minutes = "session_expiry_minutes";
        public const string retailer_block_time_hours = "login_unblock_interval";
    }
}
