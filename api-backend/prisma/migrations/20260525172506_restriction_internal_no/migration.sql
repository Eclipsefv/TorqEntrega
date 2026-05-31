/*
  Warnings:

  - A unique constraint covering the columns `[supplierId,supplierNoteNumber]` on the table `DeliveryNote` will be added. If there are existing duplicate values, this will fail.

*/
-- CreateIndex
CREATE UNIQUE INDEX "DeliveryNote_supplierId_supplierNoteNumber_key" ON "DeliveryNote"("supplierId", "supplierNoteNumber");
