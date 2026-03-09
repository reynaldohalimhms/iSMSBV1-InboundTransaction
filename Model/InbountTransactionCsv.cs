using System;

namespace isms_bv1.Model
{
    public class InboundTransactionCsv
    { }

    public class SalesOrderCsv
    {
        public string sales_order_code { get; set; }
        public string salesman_code { get; set; }
        public string salesman_name { get; set; }
        public string bppb_number { get; set; }
        public string sales_type { get; set; }
        public string customer_code { get; set; }
        public string sales_point_code { get; set; }
        public string area_code { get; set; }
        public DateTime sales_order_date { get; set; }
        public DateTime delivery_date { get; set; }
        public string price_list_code { get; set; }
        public double sales_order_net_amount { get; set; }
        public string sales_order_status { get; set; }
        public string cancellation_reason { get; set; }
        public string confirmation_no_block_customer { get; set; }
        public string sales_order_ipad_order_id { get; set; }
        public string sales_order_booking_id { get; set; }
        public string approval_status { get; set; }
        public string ayo_so_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
        public string bos_code { get; set; }
    }

    public class SalesOrderProductCsv
    {
        public string sales_order_code { get; set; }

        public string product_code { get; set; }

        public long quantity { get; set; }

        public decimal net_amount { get; set; }

        public string ayo_so_code { get; set; }

        public DateTime updated_at { get; set; }
    }

    public class SalesOrderMovementCsv
    {
        public string movement_code { get; set; }
        public string sales_order_code { get; set; }
        public string plant_code { get; set; }
        public string movement_type_code { get; set; }
        public string bppb_number { get; set; }
        public string customer_code { get; set; }
        public DateTime movement_date { get; set; }
        public string movement_status { get; set; }
        public string cancellation_reason { get; set; }
        public string ayo_so_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class SalesOrderMovementProductCsv
    {
        public string sales_order_code { get; set; }
        public string movement_code { get; set; }
        public string product_code { get; set; }
        public int quantity { get; set; }
        public string ayo_so_code { get; set; }
        public DateTime updated_at { get; set; }
    }

    public class SalesOrderInvoiceCsv
    {
        public string invoice_code { get; set; }
        public string sales_order_code { get; set; }
        public string sales_type { get; set; }
        public string invoice_legal_number { get; set; }
        public string customer_code { get; set; }
        public DateTime invoice_issue_date { get; set; }
        public DateTime invoice_due_date { get; set; }
        public string price_list_code { get; set; }
        public decimal invoice_net_amount { get; set; }
        public string status { get; set; }
        public string cancellation_reason { get; set; }
        public string ayo_so_code { get; set; }
        public string ayo_invoice_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class SalesOrderInvoiceProductCsv
    {
        public string sales_order_code { get; set; }
        public string invoice_code { get; set; }
        public string product_code { get; set; }
        public int quantity { get; set; }
        public decimal net_amount { get; set; }
        public string ayo_so_code { get; set; }
        public string ayo_invoice_code { get; set; }
        public DateTime updated_at { get; set; }
    }

    public class PaymentCsv
    {
        //receipt_code,receipt_date,receipt_type,is_payment_collection,payment_form_code,receipt_legal_number,salesman_code,salesman_name,confirmation_no_block_customer,customer_code,receipt_due_date,receipt_reference_number,receipt_amount,status,cancellation_reason,AYO_receipt_code,updated_at
        public string receipt_code { get; set; }

        public DateTime receipt_date { get; set; }
        public string receipt_type { get; set; }
        public bool is_payment_collection { get; set; }
        public string payment_form_code { get; set; }
        public string receipt_legal_number { get; set; }
        public string salesman_code { get; set; }
        public string salesman_name { get; set; }
        public string confirmation_no_block_customer { get; set; }
        public string customer_code { get; set; }
        public string sales_point_code { get; set; }
        public string area_code { get; set; }
        public DateTime receipt_due_date { get; set; }
        public string receipt_reference_number { get; set; }
        public decimal receipt_amount { get; set; }
        public string status { get; set; }
        public string cancellation_reason { get; set; }
        public string ayo_receipt_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class InvoicePaymentCsv
    {
        public string invoice_code { get; set; }
        public string receipt_code { get; set; }
        public decimal allocated_amount { get; set; }
        public string ayo_invoice_code { get; set; }
        public string ayo_receipt_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class InvoiceCreditNoteCsv
    {
        public string invoice_code { get; set; }
        public string credit_note_code { get; set; }
        public decimal allocated_amount { get; set; }
        public string ayo_invoice_code { get; set; }
        public string ayo_credit_note_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class PurchaseOrderCsv
    {
        public string purchase_order_code { get; set; }
        public string salesman_code { get; set; }
        public string salesman_name { get; set; }
        public string bppb_number { get; set; }
        public string purchase_type { get; set; }
        public string customer_code { get; set; }
        public string sales_point_code { get; set; }
        public string area_code { get; set; }
        public DateTime purchase_order_date { get; set; }
        public DateTime pickup_date { get; set; }
        public string price_list_code { get; set; }
        public decimal purchase_order_net_amount { get; set; }
        public string status { get; set; }
        public string cancellation_reason { get; set; }
        public string approval_status { get; set; }
        public string ayo_po_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
        public string bos_code { get; set; }
    }

    public class PurchaseOrderProductCsv
    {
        public string purchase_order_code { get; set; }
        public string product_code { get; set; }
        public decimal price { get; set; }
        public int quantity { get; set; }
        public string ayo_po_code { get; set; }
        public DateTime updated_at { get; set; }
    }

    public class PurchaseOrderMovementCsv
    {
        public string movement_code { get; set; }
        public DateTime movement_date { get; set; }
        public string purchase_order_code { get; set; }
        public string plant_code { get; set; }
        public string movement_type_code { get; set; }
        public string courier { get; set; }
        public string customer_code { get; set; }
        public string movement_status { get; set; }
        public string cancellation_reason { get; set; }
        public string ayo_po_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class PurchaseOrderMovementProductCsv
    {
        public string sales_order_code { get; set; }
        public string movement_code { get; set; }
        public string product_code { get; set; }
        public int quantity { get; set; }
        public string ayo_so_code { get; set; }
        public DateTime updated_at { get; set; }
    }

    public class PurchaseOrderCreditNoteCsv
    {
        public string credit_note_code { get; set; }
        public string purchase_order_code { get; set; }
        public string customer_code { get; set; }
        public string credit_note_legal_number { get; set; }
        public DateTime credit_note_issue_date { get; set; }
        public decimal credit_note_net_amount { get; set; }
        public string credit_note_status { get; set; }
        public string cancellation_reason { get; set; }
        public string ayo_po_code { get; set; }
        public string ayo_credit_note_code { get; set; }
        public DateTime updated_at { get; set; }
        public string csv_filename { get; set; }
        public long file_sequence { get; set; }
    }

    public class PurchaseOrderCreditNoteProductioCsv
    {
        public string purchase_order_code { get; set; }
        public string credit_note_code { get; set; }
        public string product_code { get; set; }
        public decimal price { get; set; }
        public long quantity { get; set; }
        public string ayo_po_code { get; set; }
        public string ayo_credit_note_code { get; set; }
        public DateTime updated_at { get; set; }
    }

    public class PricelistCsv
    {
        public DateTime start_active_date { get; set; }
        public string price_category_code { get; set; }
        public string product_code { get; set; }
        public decimal price { get; set; }
    }
}
