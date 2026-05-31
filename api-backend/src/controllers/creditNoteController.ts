import { Request, Response } from 'express';
import { prisma } from '../config/db.js';
import getNextSequence from '../helpers/invoiceWorkOrderGenerator.js';

// ─── GET all credit notes ─────────────────────────────────────────────────────
export const getCreditNotes = async (req: Request, res: Response) => {
  try {
    const notes = await prisma.creditNote.findMany({
      include: {
        supplier:     { select: { name: true, cif: true } },
        deliveryNote: { select: { internalNumber: true, supplierNoteNumber: true } },
        _count:       { select: { lines: true } }
      },
      orderBy: { createdAt: 'desc' }
    });

    res.status(200).json(notes);
  } catch (error: any) {
    res.status(500).json({ error: 'Error fetching credit notes', message: error.message });
  }
};

// ─── GET credit note by ID ────────────────────────────────────────────────────
export const getCreditNoteById = async (req: Request, res: Response) => {
  const { id } = req.params;

  try {
    const note = await prisma.creditNote.findUnique({
      where: { id: Number(id) },
      include: {
        supplier:     true,
        deliveryNote: true,
        lines: {
          include: {
            product: { select: { name: true, sku: true, buyPrice: true } }
          }
        }
      }
    });

    if (!note) return res.status(404).json({ message: 'Credit note not found' });

    res.status(200).json(note);
  } catch (error: any) {
    res.status(500).json({ error: 'Error fetching credit note', message: error.message });
  }
};

// ─── CREATE credit note ───────────────────────────────────────────────────────
export const createCreditNote = async (req: Request, res: Response) => {
  try {
    const { supplierId, deliveryNoteId, supplierCreditNumber, date, notes } = req.body;

    if (!supplierId || !supplierCreditNumber) {
      return res.status(400).json({ message: 'supplierId and supplierCreditNumber are required' });
    }

    const supplier = await prisma.supplier.findUnique({ where: { id: Number(supplierId) } });
    if (!supplier) return res.status(404).json({ message: 'Supplier not found' });

    if (deliveryNoteId) {
      const dn = await prisma.deliveryNote.findUnique({ where: { id: Number(deliveryNoteId) } });
      if (!dn) return res.status(404).json({ message: 'Delivery note not found' });
    }

    const internalNumber = await getNextSequence(prisma, 'ABN');

      const newNote = await prisma.creditNote.create({
      data: {
      internalNumber,
      supplierCreditNumber,
      supplierId:     Number(supplierId),
      deliveryNoteId: deliveryNoteId ? Number(deliveryNoteId) : null,
      Date:  date ? new Date(date) : new Date(),   // ← D mayúscula
      notes: notes || null,
      subtotal: 0,
      taxTotal: 0,
      total:    0,
      status:   'PENDING'
    }
});

    res.status(201).json(newNote);
  } catch (error: any) {
    res.status(500).json({ error: 'Error creating credit note', message: error.message, code: error.code });
  }
};

// ─── ADD line to credit note ──────────────────────────────────────────────────
// Decrements stock (opposite of delivery note) and recalculates totals.
export const addLineToCreditNote = async (req: Request, res: Response) => {
  try {
    const { creditNoteId, productId, quantity, unitCost, taxRate, discount } = req.body;

    if (!creditNoteId || !productId || !quantity || unitCost == null) {
      return res.status(400).json({ message: 'creditNoteId, productId, quantity and unitCost are required' });
    }

    const product = await prisma.product.findUnique({
      where:  { id: Number(productId) },
      select: { id: true, taxRate: true, type: true, stock: true }
    });

    if (!product) return res.status(404).json({ message: 'Product not found' });

    const effectiveTaxRate  = taxRate  != null ? Number(taxRate)  : Number(product.taxRate);
    const effectiveDiscount = discount != null ? Number(discount) : 0;
    const base       = Number(unitCost) * Number(quantity);
    const discounted = base - (base * effectiveDiscount / 100);
    const tax        = discounted * (effectiveTaxRate / 100);
    const lineTotal  = discounted + tax;

    const operations: any[] = [
      prisma.creditNoteLine.create({
        data: {
          creditNoteId: Number(creditNoteId),
          productId:    Number(productId),
          quantity:     Number(quantity),
          unitCost:     Number(unitCost),
          taxRate:      effectiveTaxRate,
          discount:     effectiveDiscount,
          lineTotal
        }
      })
    ];

if (product.type === 'ITEM') {
  // ── Stock check ──────────────────────────────────────────────────────────
  const currentStock = Number(product.stock);
  const qtyToReturn  = Number(quantity);

  if (currentStock <= 0) {
    return res.status(409).json({
      message: `Product has no stock to return (current stock: ${currentStock})`
    });
  }

  if (qtyToReturn > currentStock) {
    return res.status(409).json({
      message: `Cannot return ${qtyToReturn} units — only ${currentStock} in stock`
    });
  }
  // ─────────────────────────────────────────────────────────────────────────

  operations.push(
    prisma.product.update({
      where: { id: Number(productId) },
      data:  { stock: { decrement: qtyToReturn } }
    })
  );
}

    const [line] = await prisma.$transaction(operations);

    await recalculateCreditNoteTotals(Number(creditNoteId));

    res.status(201).json(line);
  } catch (error: any) {
    res.status(500).json({ error: 'Error adding line', message: error.message });
  }
};

// ─── UPDATE credit note header ────────────────────────────────────────────────
export const updateCreditNote = async (req: Request, res: Response) => {
  const { id } = req.params;
  const { supplierCreditNumber, status, date, notes } = req.body;

  try {
    const updated = await prisma.creditNote.update({
  where: { id: Number(id) },
  data: {
    supplierCreditNumber,
    status,
    Date:  date ? new Date(date) : undefined,
    notes: notes || null
  }
});

    res.status(200).json(updated);
  } catch (error: any) {
    if (error.code === 'P2025') return res.status(404).json({ message: 'Credit note not found' });
    res.status(500).json({ error: 'Update failed', message: error.message });
  }
};

// ─── Helper: recalculate totals ───────────────────────────────────────────────
async function recalculateCreditNoteTotals(creditNoteId: number) {
  const lines = await prisma.creditNoteLine.findMany({ where: { creditNoteId } });

  let subtotal = 0;
  let taxTotal = 0;

  for (const line of lines) {
    const base       = Number(line.unitCost) * Number(line.quantity);
    const discounted = base - (base * Number(line.discount) / 100);
    const tax        = discounted * (Number(line.taxRate) / 100);
    subtotal += discounted;
    taxTotal += tax;
  }

  await prisma.creditNote.update({
    where: { id: creditNoteId },
    data:  { subtotal, taxTotal, total: subtotal + taxTotal }
  });
}
