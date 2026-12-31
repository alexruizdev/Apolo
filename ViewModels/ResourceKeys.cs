namespace ViewModels
{
    public static class ResourceKeys
    {
        public static class Common
        {
            public const string ReasonBusy = "Messages/Reason_Busy";
            public const string ClientNotLoaded = "Messages/Client_Not_Loaded";
            public const string ServiceNotLoaded = "Messages/Service_Not_Loaded";
            public const string PayerNotLoaded = "Messages/Payer_Not_Loaded";
            public const string SessionNotLoaded = "Messages/Session_Not_Loaded";
            public const string BillNotLoaded = "Messages/Bill_Not_Loaded";
            public const string SpecificationNotLoaded = "Messages/Specification_Not_Loaded";
            public const string TipValidation = "Messages/Tip_Validation";
            public const string SelectClientValidation = "Messages/Client_Selection_Validation";
            public const string SelectServiceValidation = "Messages/Service_Selection_Validation";
            public const string SessionNameValidation = "Messages/Session_Name_Validation";
            public const string ServiceNameValidation = "Messages/Service_Name_Validation";
            public const string PersonNameValidation = "Messages/Person_Name_Validation";
            public const string SpecificationNameValidation = "Message/Specification_Name_Validation";
            public const string DurationValidation = "Messages/Duration_Validation";
            public const string DurationValueValidation = "Messages/Duration_Value_Validation";
            public const string PriceValidation = "Messages/Price_Validation";
            public const string FrequencyValidation = "Messages/Frequency_Validation";
            public const string SessionPaidValidation = "Messages/Session_Paid_Validation";
            public const string SessionBillValidation = "Messages/Session_Bill_Validation";
            public const string ChangePaymentError = "Messages/Change_Payment_Error";
            public const string MarkPaid = "Messages/Mark_Paid_Success";
            public const string SessionsMarkPaid = "Messages/Sessions_Mark_Paid_Success";
            public const string MarkPaidReason = "Messages/Mark_Paid_Reason";
            public const string MarkUnpaid = "Messages/Mark_Unpaid_Success";
            public const string SessionsMarkUnpaid = "Messages/Sessions_Mark_Unpaid_Success";
            public const string MarkUnpaidReason = "Messages/Mark_Unpaid_Reason";
            public const string BillFolderReason = "Messages/Billing_Folder_Reason";
            public const string Price = "Messages/Price";
            public const string PricePerHour = "Messages/PricePerHour";
        }

        public static class Billing
        {
            public const string StateError = "Messages/State_Bill_Error";
            public const string LoadError = "Messages/Load_Bill_Error";
            public const string LoadSessionsError = "Messages/Load_Sessions_Error";
            public const string PayerSelectedReason = "Messages/Payer_Selected_Reason";
            public const string LoadSessionsSuccess = "Messages/Load_Sessions_Success";
            public const string LoadBillSessionsError = "Messages/Load_Bill_Sessions_Error";
            public const string BillSelectedReason = "Messages/Bill_Selected_Reason";
            public const string LoadBillSessionsSuccess = "Messages/Load_Bill_Sessions_Success";
            public const string RemoveBillSessionsError = "Messages/Remove_Bill_Sessions_Error";
            public const string SessionsSelectedReason = "Messages/Sessions_Selected_Reason";
            public const string RemoveBillSessionsSuccess = "Messages/Remove_Bill_Sessions_Success";
            public const string DeleteBillError = "Messages/Delete_Bill_Error";
            public const string DeleteBillSuccess = "Messages/Delete_Bill_Success";
            public const string GenerateBillError = "Messages/Generate_Bill_Error";
            public const string GenerateBillSuccess = "Messages/Generate_Bill_Success";
            public const string ShareEmailSubject = "Messages/Share_Bill_Email_Subject";
            public const string ShareEmailBody = "Messages/Share_Bill_Email_Body";
            public const string ShareFileError = "Messages/Share_Bill_File_Error";
            public const string ShareFileSuccess = "Messages/Share_Bill_File_Success";
            public const string PrintBillError = "Messages/Print_Bill_Error";
            public const string EditBillError = "Messages/Edit_Bill_Error";
            public const string EditBillSuccess = "Messages/Edit_Bill_Success";
            public const string FilterBillError = "Messages/Filter_Bill_Error";
            public const string CreateBillError = "Messages/Create_Bill_Error";
            public const string CreateBillSuccess = "Messages/Create_Bill_Success";
            public const string BillingFolderReason = "Messages/Billing_Folder_Reason";
            public const string OpenFolder = "Messages/Open_Folder";
            public const string CreateBillTitle = "Dialogs/CreateBillTitle";
            public const string EditBillTitle = "Dialogs/EditBillTitle";
            public const string NegativeTipValidation = "Messages/Bill_Negative_Tip_Validation";
            public const string InvalidSequenceValidation = "Messages/Bill_Invalid_Sequence_Validation";
            public const string InvalidIrpfValidation = "Messages/Bill_Invalid_Irpf_Validation";
            public const string InvalidIvaValidation = "Messages/Bill_Invalid_Iva_Validation";
            public const string NoSessionsValidation = "Messages/Bill_No_Sessions_Validation";
            public const string SequenceTakenReason = "Messages/Bill_Sequence_Taken_Reason";
            public const string Paid = "Messages/Paid";
            public const string Unpaid = "Messages/Unpaid";
            public const string Invoice = "Common/Invoice";
            public const string Ticket = "Common/Ticket";
        }

        public static class Dashboard
        {
            public const string LoadError = "Messages/Load_Dashboard_Error";
            public const string Income = "Messages/Dashboard_Income";
            public const string TotalAmount = "Messages/Dashboard_Total_Amount";
            public const string HoursPerWeekFormat = "Messages/Dashboard_Hours_Per_Week";
            public const string YearlyHoursAverage = "Messages/Dashboard_Yearly_Hours_Average";
            public const string EffectiveHourlyRateFormat = "Messages/Dashboard_Effective_Hourly_Rate";
            public const string YearlyHourlyRateAverage = "Messages/Dashboard_Yearly_Hourly_Rate_Average";
            public const string LateCancellationDetail = "Messages/Dashboard_Late_Cancellation_Detail";
            public const string Paid = "Messages/Paid";
            public const string Unpaid = "Messages/Unpaid";
            public const string New = "Messages/New";
        }

        public static class Sessions
        {
            public const string AddError = "Messages/Add_Session_Error";
            public const string AddSuccess = "Messages/Add_Session_Success";
            public const string AddMultipleSuccess = "Messages/Add_Sessions_Success";
            public const string SelectDateValidation = "Messages/Session_Date_Selection_Validation";
            public const string SelectedDatesHeader = "Messages/Session_Selected_Dates";
            public const string LoadError = "Messages/Load_Session_Error";
            public const string LoadSuccess = "Messages/Load_Session_Success";
            public const string DeleteError = "Messages/Delete_Session_Error";
            public const string SessionAssigned = "Messages/SessionIsAssigned";
            public const string DeleteSuccess = "Messages/Delete_Session_Success";
            public const string EditError = "Messages/Edit_Session_Error";
            public const string EditSuccess = "Messages/Edit_Session_Success";
            public const string ClearFiltersError = "Messages/Clear Filters_Error";
            public const string EditTitle = "Message/Edit_Session";
            public const string NewTitle = "Message/New_Session";
        }

        public static class Payers
        {
            public const string LoadError = "Messages/Load_Payers_Error";
            public const string LoadSuccess = "Messages/Load_Payers_Success";
            public const string AddError = "Messages/Add_Payer_Error";
            public const string AddSuccess = "Messages/Add_Payer_Success";
            public const string DeleteError = "Messages/Delete_Payer_Error";
            public const string AssociatedClientReason = "Messages/Associated_Client_Reason";
            public const string DeleteSuccess = "Messages/Delete_Payer_Success";
            public const string EditError = "Messages/Edit_Payer_Error";
            public const string EditSuccess = "Messages/Edit_Payer_Success";
            public const string NewTitle = "Common/CreatePayer";
            public const string EditTitle = "Common/EditPayer";
        }

        public static class Proposal
        {
            public const string LoadError = "Messages/Load_Proposal_Error";
            public const string GenerateError = "Messages/Generate_Proposal_Error";
            public const string GenerateSuccess = "Messages/Generate_Proposal_Success";
            public const string Week = "Message/Week";
            public const string Month = "Message/Month";
            public const string Times = "Message/Times";
            public const string Sessions = "Message/Sessions";
        }

        public static class Services
        {
            public const string LoadError = "Message/Load_Services_Error";
            public const string AddError = "Message/Add_Service_Error";
            public const string RepeatedServiceReason = "Message/Service_Repeated_Reason";
            public const string AddSuccess = "Message/Add_Service_Success";
            public const string DeleteError = "Message/Delete_Service_Error";
            public const string DeleteSuccess = "Message/Delete_Service_Success";
            public const string EditError = "Message/Edit_Service_Error";
            public const string EditSuccess = "Message/Edit_Service_Success";
            public const string NewTitle = "Common/CreateService";
            public const string EditTitle = "Common/EditService";
        }

        public static class Settings
        {
            public const string PriceRoundingDisabled = "Settings/PriceRoundingDisabled";
            public const string PriceRoundingExample = "Settings/PriceRoundingExample";
            public const string SaveSettingsError = "Messages/Save_Settings_Error";
            public const string SaveSettingsSuccess = "Messages/Save_Settings_Success";
            public const string DeleteSettingsError = "Messages/Delete_Settings_Error";
            public const string DeleteSettingsSuccess = "Messages/Delete_Settings_Success";
            public const string DeleteDatabaseError = "Messages/Delete_Database_Error";
            public const string DeleteDatabaseSuccess = "Messages/Delete_Database_Success";
            public const string AddDummyDataSuccess = "Messages/Add_Dummy_Data_Success";
            public const string DeleteArchiveError = "Messages/Delete_Archive_Error";
            public const string DeleteArchiveSuccess = "Messages/Delete_Archive_Success";
            public const string ImportDatabaseError = "Messages/Import_Database_Error";
            public const string ImportDatabaseSuccess = "Messages/Import_Database_Success";
            public const string ImportArchiveError = "Messages/Import_Archive_Error";
            public const string ImportArchiveSuccess = "Messages/Import_Archive_Success";
            public const string ExportDatabaseError = "Messages/Export_Database_Error";
            public const string ExportDatabaseSuccess = "Messages/Export_Database_Success";
            public const string ExportArchiveError = "Messages/Export_Archive_Error";
            public const string ExportArchiveSuccess = "Messages/Export_Archive_Success";
            public const string ArchiveError = "Messages/Archive_Error";
            public const string ArchiveSuccess = "Messages/Archive_Success";
            public const string RetrieveArchiveError = "Messages/Retrieve_Archive_Error";
            public const string RetrieveArchiveSuccess = "Messages/Retrieve_Archive_Success";
            public const string ExportHeader = "Messages/Settings_Export_Header";
            public const string ExportDate = "Messages/Settings_Export_Date";
            public const string ExportResults = "Messages/Settings_Export_Results";
            public const string ExportServices = "Messages/Settings_Export_Services";
            public const string ExportPayers = "Messages/Settings_Export_Payers";
            public const string ExportClients = "Messages/Settings_Export_Clients";
            public const string ExportSpecifications = "Messages/Settings_Export_Specifications";
            public const string ExportSessions = "Messages/Settings_Export_Sessions";
            public const string ExportInvoices = "Messages/Settings_Export_Invoices";
            public const string NoFileReason = "Messages/No_File_Reason";
            public const string NoDirectoryReason = "Messages/No_Directory_Reason";
            public const string CSVUsedReason = "Messages/CSV_Used_Reason";
            public const string BackupFolderReason = "Messages/Backup_Folder_Reason";
            public const string PayerSelectionReason = "Messages/Payer_Selection_Reason";
        }

        public static class Specifications
        {
            public const string EditTitle = "Message/Edit_Specification";
            public const string NewTitle = "Message/New_Specification";
            public const string NameValidation = "Message/Specification_Name_Validation";
            public const string SaveError = "Message/Save_Specification_Error";
            public const string EditError = "Message/Edit_Specification_Error";
            public const string EditServiceError = "Message/Edit_Specification_Service_Error";
            public const string LoadError = "Message/Load_Specification_Error";
            public const string LoadSuccess = "Message/Load_Specification_Success";
            public const string RefreshError = "Message/Refresh_Specification_Error";
            public const string AddSpecError = "Message/Add_Specification_Error";
            public const string AddSpecSuccess = "Message/Add_Specification_Success";
            public const string DeleteError = "Message/Delete_Specification_Error";
            public const string DeleteSuccess = "Message/Delete_Specification_Success";
            public const string EditSuccess = "Message/Edit_Specification_Success";
            public const string CreateSessionError = "Message/Create_Session_Specification_Error";
            public const string CreateSessionSuccess = "Message/Create_Session_Specification_Success";
        }

        public static class Clients
        {
            public const string LoadError = "Messages/Load_Clients_Error";
            public const string LoadSuccess = "Messages/Load_Clients_Success";
            public const string AddError = "Messages/Add_Client_Error";
            public const string AddSuccess = "Messages/Add_Client_Success";
            public const string AddExtra = "Messages/Add_Client_Extra";
            public const string DeleteError = "Messages/Delete_Client_Error";
            public const string DeleteSuccess = "Messages/Delete_Client_Success";
            public const string EditError = "Messages/Edit_Client_Error";
            public const string EditSuccess = "Messages/Edit_Client_Success";
            public const string NewTitle = "Common/CreateClient";
            public const string EditTitle = "Common/EditClient";
            public const string SelectPayerValidation = "Messages/Payer_Selection_Reason";
        }
    }
}
