@echo off
setlocal
cd /d "%~dp0"

echo Running inbound transaction test...

iSMSBV1.InboundTransaction.exe importcsv ^
  --dbconnection_main="c:\args\bv1\config\bv1_db_dev_main_inbound.txt" ^
  --dbconnection_mail="c:\args\bv1\config\bv1_db_mail.txt" ^
  --dbconnection="c:\args\bv1\config\bv1_db_dev.txt" ^
  --filequery_main="c:\args\bv1\query\inbound_trans_counter.txt" ^
  --filequery="c:\args\bv1\query\inbound_trans_v2.txt" ^
  --jobname="bv1-inbound_transaction" ^
  --csvinbound="C:\args\BV1\Inbound\Transaction" ^
  --filekey="c:\args\bv1\config\key.txt" ^
  --fileupload="c:\args\bv1\config\fileupload.txt" ^
  --s3bucket="C:\args\BV1\Config\s3_bucket.csv" ^
  --logger="c:\args\bv1\config\nlog_inbound_transaction.config"

echo ExitCode=%ERRORLEVEL%
pause